using System.Buffers;
using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Operations;

namespace DarkVessels.Infrastructure.Providers;

/// <summary>
/// Bounded Sentinel Hub OAuth and Sentinel-1 catalogue adapter. The adapter is
/// intentionally not registered in Web or Worker composition yet: preview
/// acquisition, provenance persistence, and the live customer flow remain a
/// separate implementation boundary.
/// </summary>
public sealed class CopernicusDataProvider : IInvestigationDataProvider
{
    private const int MaximumTokenResponseBytes = 16 * 1024;
    private const int MaximumCatalogResponseBytes = 1024 * 1024;
    private const int MaximumCatalogRequestBytes = 64 * 1024;
    private const int MaximumAoiPositions = 512;
    private const int MaximumSourceIdentifierLength = 256;
    private const string SentinelOneCollection = "sentinel-1-grd";
    private static readonly Uri TokenEndpoint = new(
        "https://identity.dataspace.copernicus.eu/auth/realms/CDSE/protocol/openid-connect/token");
    private static readonly Uri CatalogSearchEndpoint = new(
        "https://sh.dataspace.copernicus.eu/catalog/v1/search");
    private static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web);

    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _tokenRefreshLock = new(1, 1);
    private CachedAccessToken? _cachedAccessToken;

    public CopernicusDataProvider(
        HttpClient httpClient,
        string clientId,
        string clientSecret,
        TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientSecret);
        ArgumentNullException.ThrowIfNull(timeProvider);

        _httpClient = httpClient;
        _clientId = clientId;
        _clientSecret = clientSecret;
        _timeProvider = timeProvider;
    }

    public async Task<ProviderOfferSearchOutcome> FindOffersAsync(
        ProviderOfferSearchRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (request.AreaOfInterest.Positions.Count > MaximumAoiPositions)
        {
            return new ProviderOfferSearchFailure(DiagnosticKind.RequestRejected);
        }

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(request.Bounds.OfferSearchTimeout);

        try
        {
            var tokenOutcome = await GetAccessTokenAsync(timeout.Token);
            if (tokenOutcome.FailureKind is { } tokenFailure)
            {
                return new ProviderOfferSearchFailure(tokenFailure);
            }

            using var catalogRequest = CreateCatalogRequest(request, tokenOutcome.AccessToken!);
            if (catalogRequest is null)
            {
                return new ProviderOfferSearchFailure(DiagnosticKind.RequestRejected);
            }

            using var response = await _httpClient.SendAsync(
                catalogRequest,
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);
            if (!response.IsSuccessStatusCode)
            {
                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    InvalidateCachedToken(tokenOutcome.AccessToken!);
                }

                return new ProviderOfferSearchFailure(ClassifyStatus(response.StatusCode));
            }

            var responseBytes = await ReadBoundedAsync(
                response.Content,
                MaximumCatalogResponseBytes,
                timeout.Token);
            return responseBytes is null
                ? new ProviderOfferSearchFailure(DiagnosticKind.MalformedResponse)
                : ParseCatalogResponse(responseBytes, request);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return new ProviderOfferSearchFailure(DiagnosticKind.RequestTimedOut);
        }
        catch (HttpRequestException)
        {
            return new ProviderOfferSearchFailure(DiagnosticKind.ProviderUnavailable);
        }
        catch (IOException)
        {
            return new ProviderOfferSearchFailure(DiagnosticKind.ProviderUnavailable);
        }
    }

    public Task<ProviderAcquisitionOutcome> AcquireAsync(
        ProviderAcquisitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        cancellationToken.ThrowIfCancellationRequested();

        // A real preview must not be requested until the bounded Process API,
        // preview storage, and provenance presentation contract is complete.
        return Task.FromResult<ProviderAcquisitionOutcome>(
            new ProviderAcquisitionFailure(DiagnosticKind.AuthenticationOrConfiguration));
    }

    private async Task<TokenOutcome> GetAccessTokenAsync(CancellationToken cancellationToken)
    {
        var now = _timeProvider.GetUtcNow();
        var cachedToken = Volatile.Read(ref _cachedAccessToken);
        if (cachedToken?.CanReuseAt(now) == true)
        {
            return TokenOutcome.Success(cachedToken.Value);
        }

        await _tokenRefreshLock.WaitAsync(cancellationToken);
        try
        {
            now = _timeProvider.GetUtcNow();
            cachedToken = Volatile.Read(ref _cachedAccessToken);
            if (cachedToken?.CanReuseAt(now) == true)
            {
                return TokenOutcome.Success(cachedToken.Value);
            }

            using var request = new HttpRequestMessage(HttpMethod.Post, TokenEndpoint)
            {
                Content = new FormUrlEncodedContent(
                [
                    new KeyValuePair<string, string>("grant_type", "client_credentials"),
                    new KeyValuePair<string, string>("client_id", _clientId),
                    new KeyValuePair<string, string>("client_secret", _clientSecret)
                ])
            };
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                return TokenOutcome.Failure(ClassifyTokenStatus(response.StatusCode));
            }

            var responseBytes = await ReadBoundedAsync(
                response.Content,
                MaximumTokenResponseBytes,
                cancellationToken);
            if (responseBytes is null || !TryParseToken(responseBytes, now, out var token))
            {
                return TokenOutcome.Failure(DiagnosticKind.MalformedResponse);
            }

            Volatile.Write(ref _cachedAccessToken, token);
            return TokenOutcome.Success(token!.Value);
        }
        finally
        {
            _tokenRefreshLock.Release();
        }
    }

    private static HttpRequestMessage? CreateCatalogRequest(
        ProviderOfferSearchRequest request,
        string accessToken)
    {
        var ring = request.AreaOfInterest.Positions
            .Select(position => new[] { position.Longitude, position.Latitude })
            .ToArray();
        var payload = new
        {
            collections = new[] { SentinelOneCollection },
            datetime = string.Create(
                CultureInfo.InvariantCulture,
                $"{request.DateRange.Start:yyyy-MM-dd}T00:00:00Z/{request.DateRange.End:yyyy-MM-dd}T23:59:59.9999999Z"),
            intersects = new
            {
                type = "Polygon",
                coordinates = new[] { ring }
            },
            limit = request.Bounds.MaximumOffersPerSelection,
            fields = new
            {
                include = new[] { "type", "id", "collection", "bbox", "properties.datetime" },
                exclude = new[] { "geometry", "links", "assets" }
            }
        };

        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, RequestJsonOptions);
        if (payloadBytes.Length > MaximumCatalogRequestBytes)
        {
            return null;
        }

        var content = new ByteArrayContent(payloadBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var catalogRequest = new HttpRequestMessage(HttpMethod.Post, CatalogSearchEndpoint)
        {
            Content = content
        };
        catalogRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        catalogRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/geo+json"));
        return catalogRequest;
    }

    private static ProviderOfferSearchOutcome ParseCatalogResponse(
        byte[] responseBytes,
        ProviderOfferSearchRequest request)
    {
        try
        {
            using var document = JsonDocument.Parse(responseBytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !HasStringValue(root, "type", "FeatureCollection") ||
                !root.TryGetProperty("features", out var features) ||
                features.ValueKind != JsonValueKind.Array ||
                features.GetArrayLength() > request.Bounds.MaximumOffersPerSelection)
            {
                return MalformedSearch();
            }

            if (features.GetArrayLength() == 0)
            {
                return new ProviderNoOffers();
            }

            var sourceIdentifiers = new HashSet<string>(StringComparer.Ordinal);
            var offers = new List<ProviderOffer>(features.GetArrayLength());
            foreach (var feature in features.EnumerateArray())
            {
                if (!TryReadOffer(feature, request, out var offer) ||
                    !sourceIdentifiers.Add(offer!.SourceIdentifier))
                {
                    return MalformedSearch();
                }

                offers.Add(offer);
            }

            return new ProviderOffersFound(
                offers
                    .OrderBy(offer => offer.AcquiredAtUtc)
                    .ThenBy(offer => offer.SourceIdentifier, StringComparer.Ordinal)
                    .ToArray());
        }
        catch (JsonException)
        {
            return MalformedSearch();
        }
        catch (ArgumentException)
        {
            return MalformedSearch();
        }
    }

    private static bool TryReadOffer(
        JsonElement feature,
        ProviderOfferSearchRequest request,
        out ProviderOffer? offer)
    {
        offer = null;
        if (feature.ValueKind != JsonValueKind.Object ||
            !HasStringValue(feature, "type", "Feature") ||
            !HasStringValue(feature, "collection", SentinelOneCollection) ||
            !feature.TryGetProperty("id", out var idElement) ||
            idElement.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        var sourceIdentifier = idElement.GetString();
        if (string.IsNullOrWhiteSpace(sourceIdentifier) ||
            sourceIdentifier.Length > MaximumSourceIdentifierLength ||
            !IsSafeSourceIdentifier(sourceIdentifier) ||
            !TryReadSpatialContext(feature, request, out var spatialContext) ||
            !TryReadAcquiredAtUtc(feature, out var acquiredAtUtc))
        {
            return false;
        }

        var acquiredDate = DateOnly.FromDateTime(acquiredAtUtc.UtcDateTime);
        if (acquiredDate < request.DateRange.Start || acquiredDate > request.DateRange.End)
        {
            return false;
        }

        offer = new ProviderOffer(
            CreateOfferId(sourceIdentifier),
            "sentinel-1",
            sourceIdentifier,
            acquiredAtUtc,
            spatialContext!);
        return true;
    }

    private static bool TryReadSpatialContext(
        JsonElement feature,
        ProviderOfferSearchRequest request,
        out OfferSpatialContext? spatialContext)
    {
        spatialContext = null;
        if (!feature.TryGetProperty("bbox", out var bbox) ||
            bbox.ValueKind != JsonValueKind.Array ||
            bbox.GetArrayLength() is not (4 or 6))
        {
            return false;
        }

        var coordinates = bbox.EnumerateArray().ToArray();
        if (coordinates.Any(value => value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out _)))
        {
            return false;
        }

        var values = coordinates.Select(coordinate => coordinate.GetDouble()).ToArray();
        if (values.Any(value => !double.IsFinite(value)))
        {
            return false;
        }

        var minimumLongitude = values[0];
        var minimumLatitude = values[1];
        var maximumLongitude = values.Length == 4 ? values[2] : values[3];
        var maximumLatitude = values.Length == 4 ? values[3] : values[4];
        if (
            minimumLongitude is < -180 or > 180 ||
            maximumLongitude is < -180 or > 180 ||
            minimumLatitude is < -90 or > 90 ||
            maximumLatitude is < -90 or > 90 ||
            minimumLongitude >= maximumLongitude ||
            minimumLatitude >= maximumLatitude)
        {
            return false;
        }

        var aoiMinimumLongitude = request.AreaOfInterest.Positions.Min(position => position.Longitude);
        var aoiMinimumLatitude = request.AreaOfInterest.Positions.Min(position => position.Latitude);
        var aoiMaximumLongitude = request.AreaOfInterest.Positions.Max(position => position.Longitude);
        var aoiMaximumLatitude = request.AreaOfInterest.Positions.Max(position => position.Latitude);
        if (maximumLongitude < aoiMinimumLongitude ||
            minimumLongitude > aoiMaximumLongitude ||
            maximumLatitude < aoiMinimumLatitude ||
            minimumLatitude > aoiMaximumLatitude)
        {
            return false;
        }

        spatialContext = new OfferSpatialContext(
            minimumLongitude,
            minimumLatitude,
            maximumLongitude,
            maximumLatitude);
        return true;
    }

    private static bool TryReadAcquiredAtUtc(
        JsonElement feature,
        out DateTimeOffset acquiredAtUtc)
    {
        acquiredAtUtc = default;
        return feature.TryGetProperty("properties", out var properties) &&
            properties.ValueKind == JsonValueKind.Object &&
            properties.TryGetProperty("datetime", out var dateTimeElement) &&
            dateTimeElement.ValueKind == JsonValueKind.String &&
            DateTimeOffset.TryParse(
                dateTimeElement.GetString(),
                CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
                out acquiredAtUtc) &&
            acquiredAtUtc.Offset == TimeSpan.Zero;
    }

    private static string CreateOfferId(string sourceIdentifier)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(sourceIdentifier));
        return $"cdse-s1-{Convert.ToHexString(hash).ToLowerInvariant()}";
    }

    private static bool HasStringValue(JsonElement element, string propertyName, string expectedValue) =>
        element.TryGetProperty(propertyName, out var property) &&
        property.ValueKind == JsonValueKind.String &&
        string.Equals(property.GetString(), expectedValue, StringComparison.Ordinal);

    private static bool IsSafeSourceIdentifier(string sourceIdentifier) =>
        sourceIdentifier.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');

    private static bool TryParseToken(
        byte[] responseBytes,
        DateTimeOffset receivedAtUtc,
        out CachedAccessToken? token)
    {
        token = null;
        try
        {
            using var document = JsonDocument.Parse(responseBytes);
            var root = document.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("access_token", out var accessTokenElement) ||
                accessTokenElement.ValueKind != JsonValueKind.String ||
                !root.TryGetProperty("expires_in", out var expiresInElement) ||
                expiresInElement.ValueKind != JsonValueKind.Number ||
                !expiresInElement.TryGetInt32(out var expiresInSeconds) ||
                expiresInSeconds <= 0)
            {
                return false;
            }

            var accessToken = accessTokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken) ||
                accessToken.Length > MaximumTokenResponseBytes ||
                !IsToken68(accessToken))
            {
                return false;
            }

            if (root.TryGetProperty("token_type", out var tokenTypeElement) &&
                (tokenTypeElement.ValueKind != JsonValueKind.String ||
                 !string.Equals(tokenTypeElement.GetString(), "Bearer", StringComparison.OrdinalIgnoreCase)))
            {
                return false;
            }

            var lifetime = TimeSpan.FromSeconds(expiresInSeconds);
            var refreshLead = TimeSpan.FromSeconds(Math.Min(60, lifetime.TotalSeconds / 2));
            token = new CachedAccessToken(
                accessToken,
                receivedAtUtc.Add(lifetime).Subtract(refreshLead));
            return true;
        }
        catch (JsonException)
        {
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }

    private static async Task<byte[]?> ReadBoundedAsync(
        HttpContent content,
        int maximumBytes,
        CancellationToken cancellationToken)
    {
        if (content.Headers.ContentLength is long contentLength && contentLength > maximumBytes)
        {
            return null;
        }

        await using var input = await content.ReadAsStreamAsync(cancellationToken);
        using var output = new MemoryStream();
        var buffer = ArrayPool<byte>.Shared.Rent(8192);
        try
        {
            while (true)
            {
                var read = await input.ReadAsync(buffer.AsMemory(0, buffer.Length), cancellationToken);
                if (read == 0)
                {
                    return output.ToArray();
                }

                if (output.Length + read > maximumBytes)
                {
                    return null;
                }

                await output.WriteAsync(buffer.AsMemory(0, read), cancellationToken);
            }
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }

    private static DiagnosticKind ClassifyStatus(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
            DiagnosticKind.AuthenticationOrConfiguration,
        HttpStatusCode.RequestTimeout => DiagnosticKind.RequestTimedOut,
        HttpStatusCode.TooManyRequests => DiagnosticKind.RateLimited,
        >= HttpStatusCode.InternalServerError => DiagnosticKind.ProviderUnavailable,
        _ => DiagnosticKind.RequestRejected
    };

    private static DiagnosticKind ClassifyTokenStatus(HttpStatusCode statusCode) => statusCode switch
    {
        HttpStatusCode.BadRequest or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden =>
            DiagnosticKind.AuthenticationOrConfiguration,
        _ => ClassifyStatus(statusCode)
    };

    private void InvalidateCachedToken(string accessToken)
    {
        var cachedToken = Volatile.Read(ref _cachedAccessToken);
        if (cachedToken is not null &&
            string.Equals(cachedToken.Value, accessToken, StringComparison.Ordinal))
        {
            Interlocked.CompareExchange(ref _cachedAccessToken, null, cachedToken);
        }
    }

    private static bool IsToken68(string accessToken) =>
        accessToken.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '-' or '.' or '_' or '~' or '+' or '/' or '=');

    private static ProviderOfferSearchFailure MalformedSearch() =>
        new(DiagnosticKind.MalformedResponse);

    private sealed record CachedAccessToken(string Value, DateTimeOffset RefreshAtUtc)
    {
        public bool CanReuseAt(DateTimeOffset utcNow) => utcNow < RefreshAtUtc;
    }

    private sealed record TokenOutcome(string? AccessToken, DiagnosticKind? FailureKind)
    {
        public static TokenOutcome Success(string accessToken) => new(accessToken, null);

        public static TokenOutcome Failure(DiagnosticKind failureKind) => new(null, failureKind);
    }
}
