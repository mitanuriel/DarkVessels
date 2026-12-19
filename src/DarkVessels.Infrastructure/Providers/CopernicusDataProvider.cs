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
/// Bounded Sentinel Hub catalogue and rendered previews for radar and optical orders.
/// </summary>
public sealed class CopernicusDataProvider : IInvestigationDataProvider
{
    private const int MaximumTokenResponseBytes = 16 * 1024;
    private const int MaximumCatalogResponseBytes = 1024 * 1024;
    private const int MaximumCatalogRequestBytes = 64 * 1024;
    private const int MaximumProcessRequestBytes = 64 * 1024;
    private const int MaximumAoiPositions = 512;
    private const int MaximumSourceIdentifierLength = 256;
    private const int PreviewDimensionPixels = 256;
    private const string SentinelOneCollection = "sentinel-1-grd";
    private const string SentinelTwoCollection = "sentinel-2-l2a";

    private static string CatalogCollection(string collection) =>
        collection == "sentinel-2" ? SentinelTwoCollection : SentinelOneCollection;

    private const string PreviewContentType = "image/png";
    private const string ProcessArchiveContentType = "application/x-tar";
    private const string PreviewReferencePrefix = "preview://v1/";
    private const string PreviewReferenceSuffix = ".png";
    private const int PreviewReferenceTokenLength = 64;
    private static readonly Uri TokenEndpoint = new(
        "https://identity.dataspace.copernicus.eu/auth/realms/CDSE/protocol/openid-connect/token");
    private static readonly Uri CatalogSearchEndpoint = new(
        "https://sh.dataspace.copernicus.eu/catalog/v1/search");
    private static readonly Uri ProcessEndpoint = new(
        "https://sh.dataspace.copernicus.eu/process/v1");
    private static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
    };
    private const string OpticalEvalscript = """
        //VERSION=3
        const selected = __PRODUCT__;
        function setup() {
          return {
            input: [{ bands: ["B04", "B03", "B02", "dataMask"] }],
            mosaicking: Mosaicking.TILE,
            output: { id: "default", bands: 4 }
          };
        }

        let hasValidData = false;

        function matches(tile) {
          return (tile.sentinel2ProductId || "").replace(/\.SAFE$/, "") === selected;
        }

        function evaluatePixel(samples, scenes) {
          const index = scenes.tiles.findIndex(matches);
          const pixel = samples[index];
          if (!pixel || pixel.dataMask !== 1) return [0, 0, 0, 0];
          hasValidData = true;
          return [pixel.B04 * 2.5, pixel.B03 * 2.5, pixel.B02 * 2.5, 1];
        }

        function updateOutputMetadata(scenes, inputMetadata, outputMetadata) {
          const tiles = scenes.tiles.filter(matches);
          const products = (tiles.length ? tiles : scenes.tiles).map(tile => ({
            sourceIdentifier: tile.sentinel2ProductId,
            acquiredAtUtc: tile.date
          }));
          outputMetadata.userData = { products, hasValidData };
        }
        """;

    private const string PreviewEvalscript = """
        //VERSION=3
        function setup() {
          return {
            input: ["VV", "dataMask"],
            mosaicking: Mosaicking.ORBIT,
            output: { id: "default", bands: 4 }
          };
        }

        let hasValidData = false;

        function evaluatePixel(samples) {
          if (!samples.length) return [0, 0, 0, 0];
          const sample = samples.find(candidate => candidate.dataMask === 1) || samples[0];
          if (sample.dataMask === 1) hasValidData = true;
          const value = Math.min(
            1,
            Math.max(0, Math.log(Math.max(sample.VV, 0.000001)) * 0.21714724095 + 1)
          );
          return [value, value, value, sample.dataMask];
        }

        function updateOutputMetadata(scenes, inputMetadata, outputMetadata) {
          const products = [];
          for (const orbit of scenes.orbits || []) {
            for (const tile of orbit.tiles || []) {
              products.push({
                sourceIdentifier: tile.sentinel1ProductId,
                acquiredAtUtc: tile.date
              });
            }
          }
          outputMetadata.userData = { products, hasValidData };
        }
        """;

    private readonly HttpClient _httpClient;
    private readonly string _clientId;
    private readonly string _clientSecret;
    private readonly TimeProvider _timeProvider;
    private readonly IProviderPreviewStore? _previewStore;
    private readonly SemaphoreSlim _tokenRefreshLock = new(1, 1);
    private CachedAccessToken? _cachedAccessToken;

    public CopernicusDataProvider(
        HttpClient httpClient,
        string clientId,
        string clientSecret,
        TimeProvider timeProvider)
        : this(
            httpClient,
            clientId,
            clientSecret,
            timeProvider,
            previewStore: null,
            requirePreviewStore: false)
    {
    }

    public CopernicusDataProvider(
        HttpClient httpClient,
        string clientId,
        string clientSecret,
        TimeProvider timeProvider,
        IProviderPreviewStore previewStore)
        : this(httpClient, clientId, clientSecret, timeProvider, previewStore, requirePreviewStore: true)
    {
    }

    private CopernicusDataProvider(
        HttpClient httpClient,
        string clientId,
        string clientSecret,
        TimeProvider timeProvider,
        IProviderPreviewStore? previewStore,
        bool requirePreviewStore)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientId);
        ArgumentException.ThrowIfNullOrWhiteSpace(clientSecret);
        ArgumentNullException.ThrowIfNull(timeProvider);
        if (requirePreviewStore)
        {
            ArgumentNullException.ThrowIfNull(previewStore);
        }

        _httpClient = httpClient;
        _clientId = clientId;
        _clientSecret = clientSecret;
        _timeProvider = timeProvider;
        _previewStore = previewStore;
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

    public async Task<ProviderAcquisitionOutcome> AcquireAsync(
        ProviderAcquisitionRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (_previewStore is null)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new ProviderAcquisitionFailure(DiagnosticKind.AuthenticationOrConfiguration);
        }

        if (request.AreaOfInterest.Positions.Count > MaximumAoiPositions ||
            request.Bounds.MaximumPreviewWidthPixels < PreviewDimensionPixels ||
            request.Bounds.MaximumPreviewHeightPixels < PreviewDimensionPixels ||
            !IsOfferInsideTrustedRequest(request))
        {
            return new ProviderAcquisitionFailure(DiagnosticKind.RequestRejected);
        }

        const int width = PreviewDimensionPixels;
        const int height = PreviewDimensionPixels;
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(request.Bounds.AcquisitionTimeout);

        try
        {
            var tokenOutcome = await GetAccessTokenAsync(timeout.Token);
            if (tokenOutcome.FailureKind is { } tokenFailure)
            {
                return new ProviderAcquisitionFailure(tokenFailure);
            }

            using var processRequest = CreateProcessRequest(
                request,
                tokenOutcome.AccessToken!,
                width,
                height);
            if (processRequest is null)
            {
                return new ProviderAcquisitionFailure(DiagnosticKind.RequestRejected);
            }

            using var response = await _httpClient.SendAsync(
                processRequest,
                HttpCompletionOption.ResponseHeadersRead,
                timeout.Token);
            if (response.StatusCode != HttpStatusCode.OK)
            {
                if (response.IsSuccessStatusCode)
                {
                    return new ProviderAcquisitionFailure(DiagnosticKind.MalformedResponse);
                }

                if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
                {
                    InvalidateCachedToken(tokenOutcome.AccessToken!);
                }

                return new ProviderAcquisitionFailure(ClassifyStatus(response.StatusCode));
            }

            if (!string.Equals(
                    response.Content.Headers.ContentType?.MediaType,
                    ProcessArchiveContentType,
                    StringComparison.OrdinalIgnoreCase))
            {
                return new ProviderAcquisitionFailure(DiagnosticKind.MalformedResponse);
            }

            var responseBytes = await ReadBoundedAsync(
                response.Content,
                checked((int)request.Bounds.MaximumPreviewBytes),
                timeout.Token);
            if (responseBytes is null)
            {
                return new ProviderAcquisitionFailure(DiagnosticKind.MalformedResponse);
            }

            var archiveOutcome = CopernicusProcessArchive.Parse(responseBytes, request);
            if (archiveOutcome is CopernicusProcessArchiveNoData)
            {
                return new ProviderAcquisitionNoData();
            }

            if (archiveOutcome is not CopernicusProcessArchiveSucceeded success)
            {
                return new ProviderAcquisitionFailure(DiagnosticKind.MalformedResponse);
            }

            await using var preview = new MemoryStream(success.Preview, writable: false);
            var stored = await _previewStore.StoreAsync(
                preview,
                new ProviderPreviewStorageRequest(
                    PreviewContentType,
                    width,
                    height,
                    request.Bounds.MaximumPreviewBytes),
                timeout.Token);
            if (stored is null ||
                !IsValidStoredPreview(stored, request.Bounds.MaximumPreviewBytes, width, height))
            {
                return new ProviderAcquisitionFailure(DiagnosticKind.MalformedResponse);
            }

            return new ProviderAcquisitionSucceeded(
                CreatePreviewResultId(request, width, height),
                request.Offer.SourceIdentifier,
                request.Offer.AcquiredAtUtc,
                stored.PreviewReference,
                stored.ContentType,
                stored.ByteCount,
                ProviderAcquisitionSucceeded.SummaryFor(request.Offer.Collection));
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return new ProviderAcquisitionFailure(DiagnosticKind.RequestTimedOut);
        }
        catch (HttpRequestException)
        {
            return new ProviderAcquisitionFailure(DiagnosticKind.ProviderUnavailable);
        }
        catch (UnauthorizedAccessException)
        {
            return new ProviderAcquisitionFailure(DiagnosticKind.ProviderUnavailable);
        }
        catch (IOException)
        {
            return new ProviderAcquisitionFailure(DiagnosticKind.ProviderUnavailable);
        }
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
            collections = new[] { CatalogCollection(request.Collection) },
            datetime = string.Create(
                CultureInfo.InvariantCulture,
                $"{request.DateRange.Start:yyyy-MM-dd}T00:00:00Z/{request.DateRange.End:yyyy-MM-dd}T23:59:59.9999999Z"),
            intersects = new
            {
                type = "Polygon",
                coordinates = new[] { ring }
            },
            filter = request.Collection == "sentinel-2" ? null : "sar:instrument_mode='IW' and s1:polarization='DV' and s1:resolution='HIGH'",
            limit = request.Bounds.MaximumOffersPerSelection,
            fields = new
            {
                include = request.Collection == "sentinel-2"
                    ? new[] { "type", "id", "collection", "bbox", "properties.datetime", "properties.eo:cloud_cover" }
                    : new[]
                {
                    "type",
                    "id",
                    "collection",
                    "bbox",
                    "properties.datetime",
                    "properties.sar:instrument_mode",
                    "properties.s1:polarization",
                    "properties.s1:resolution"
                },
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

    private static HttpRequestMessage? CreateProcessRequest(
        ProviderAcquisitionRequest request,
        string accessToken,
        int width,
        int height)
    {
        var positions = request.AreaOfInterest.Positions;
        var ring = positions
            .Select(position => new[] { position.Longitude, position.Latitude })
            .ToArray();
        var optical = request.Offer.Collection == "sentinel-2";
        var instant = request.Offer.AcquiredAtUtc;
        var acquiredDate = DateOnly.FromDateTime(instant.UtcDateTime);
        var payload = new
        {
            input = new
            {
                bounds = new
                {
                    bbox = new[]
                    {
                        positions.Min(position => position.Longitude),
                        positions.Min(position => position.Latitude),
                        positions.Max(position => position.Longitude),
                        positions.Max(position => position.Latitude)
                    },
                    geometry = new
                    {
                        type = "Polygon",
                        coordinates = new[] { ring }
                    },
                    properties = new
                    {
                        crs = "http://www.opengis.net/def/crs/OGC/1.3/CRS84"
                    }
                },
                data = new object[]
                {
                    optical ? new
                    {
                        type = SentinelTwoCollection,
                        dataFilter = new
                        {
                            timeRange = new
                            {
                                from = instant.AddSeconds(-1).UtcDateTime,
                                to = instant.AddSeconds(1).UtcDateTime
                            },
                            mosaickingOrder = "mostRecent"
                        }
                    } : new
                    {
                        type = SentinelOneCollection,
                        dataFilter = new
                        {
                            timeRange = new
                            {
                                from = string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"{acquiredDate:yyyy-MM-dd}T00:00:00Z"),
                                to = string.Create(
                                    CultureInfo.InvariantCulture,
                                    $"{acquiredDate:yyyy-MM-dd}T23:59:59.9999999Z")
                            },
                            mosaickingOrder = "mostRecent",
                            resolution = "HIGH",
                            acquisitionMode = "IW",
                            polarization = "DV"
                        },
                        processing = new
                        {
                            backCoeff = "GAMMA0_ELLIPSOID",
                            orthorectify = true,
                            demInstance = "COPERNICUS_30"
                        }
                    }
                }
            },
            output = new
            {
                width,
                height,
                responses = new object[]
                {
                    new
                    {
                        identifier = "default",
                        format = new { type = PreviewContentType }
                    },
                    new
                    {
                        identifier = "userdata",
                        format = new { type = "application/json" }
                    }
                }
            },
            evalscript = optical
                ? OpticalEvalscript.Replace("__PRODUCT__", JsonSerializer.Serialize(
                    OpticalProductKey(request.Offer.SourceIdentifier)), StringComparison.Ordinal)
                : PreviewEvalscript
        };

        var payloadBytes = JsonSerializer.SerializeToUtf8Bytes(payload, RequestJsonOptions);
        if (payloadBytes.Length > MaximumProcessRequestBytes)
        {
            return null;
        }

        var content = new ByteArrayContent(payloadBytes);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json");

        var processRequest = new HttpRequestMessage(HttpMethod.Post, ProcessEndpoint)
        {
            Content = content
        };
        processRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        processRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue(ProcessArchiveContentType));
        return processRequest;
    }

    private static bool IsOfferInsideTrustedRequest(ProviderAcquisitionRequest request)
    {
        var sourceIdentifier = request.Offer.SourceIdentifier;
        var acquiredDate = DateOnly.FromDateTime(request.Offer.AcquiredAtUtc.UtcDateTime);
        var spatialContext = request.Offer.SpatialContext;
        if ((request.Offer.Collection == "sentinel-2" && !IsOpticalProduct(sourceIdentifier)) ||
            sourceIdentifier.Length > MaximumSourceIdentifierLength ||
            !IsSafeSourceIdentifier(sourceIdentifier) ||
            acquiredDate < request.DateRange.Start ||
            acquiredDate > request.DateRange.End ||
            !IsValidSpatialContext(spatialContext))
        {
            return false;
        }

        var positions = request.AreaOfInterest.Positions;
        var minimumLongitude = positions.Min(position => position.Longitude);
        var minimumLatitude = positions.Min(position => position.Latitude);
        var maximumLongitude = positions.Max(position => position.Longitude);
        var maximumLatitude = positions.Max(position => position.Latitude);
        return spatialContext.MaximumLongitude >= minimumLongitude &&
            spatialContext.MinimumLongitude <= maximumLongitude &&
            spatialContext.MaximumLatitude >= minimumLatitude &&
            spatialContext.MinimumLatitude <= maximumLatitude;
    }

    private static bool IsValidSpatialContext(OfferSpatialContext context) =>
        double.IsFinite(context.MinimumLongitude) &&
        double.IsFinite(context.MinimumLatitude) &&
        double.IsFinite(context.MaximumLongitude) &&
        double.IsFinite(context.MaximumLatitude) &&
        context.MinimumLongitude is >= -180 and <= 180 &&
        context.MaximumLongitude is >= -180 and <= 180 &&
        context.MinimumLatitude is >= -90 and <= 90 &&
        context.MaximumLatitude is >= -90 and <= 90 &&
        context.MinimumLongitude < context.MaximumLongitude &&
        context.MinimumLatitude < context.MaximumLatitude;

    private static bool IsValidStoredPreview(
        StoredProviderPreview stored,
        long maximumBytes,
        int maximumWidth,
        int maximumHeight) =>
        string.Equals(stored.ContentType, PreviewContentType, StringComparison.Ordinal) &&
        stored.ByteCount > 0 &&
        stored.ByteCount <= maximumBytes &&
        stored.Width == maximumWidth &&
        stored.Height == maximumHeight &&
        IsValidPreviewReference(stored.PreviewReference);

    private static bool IsValidPreviewReference(string? previewReference)
    {
        if (previewReference is null ||
            previewReference.Length !=
                PreviewReferencePrefix.Length + PreviewReferenceTokenLength + PreviewReferenceSuffix.Length ||
            !previewReference.StartsWith(PreviewReferencePrefix, StringComparison.Ordinal) ||
            !previewReference.EndsWith(PreviewReferenceSuffix, StringComparison.Ordinal))
        {
            return false;
        }

        var token = previewReference.AsSpan(
            PreviewReferencePrefix.Length,
            PreviewReferenceTokenLength);
        foreach (var character in token)
        {
            if (!char.IsAsciiDigit(character) && character is not (>= 'a' and <= 'f'))
            {
                return false;
            }
        }

        return true;
    }

    private static string CreatePreviewResultId(
        ProviderAcquisitionRequest request,
        int width,
        int height)
    {
        var canonical = new StringBuilder()
            .Append(request.Offer.SourceIdentifier)
            .Append('|')
            .Append(request.Offer.AcquiredAtUtc.ToString("O", CultureInfo.InvariantCulture))
            .Append('|')
            .Append(width.ToString(CultureInfo.InvariantCulture))
            .Append('x')
            .Append(height.ToString(CultureInfo.InvariantCulture));
        foreach (var position in request.AreaOfInterest.Positions)
        {
            canonical
                .Append('|')
                .Append(position.Longitude.ToString("R", CultureInfo.InvariantCulture))
                .Append(',')
                .Append(position.Latitude.ToString("R", CultureInfo.InvariantCulture));
        }

        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(canonical.ToString()));
        return $"cdse-preview-{Convert.ToHexString(hash).ToLowerInvariant()}";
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
            !HasStringValue(feature, "collection", CatalogCollection(request.Collection)) ||
            !feature.TryGetProperty("id", out var idElement) ||
            idElement.ValueKind != JsonValueKind.String ||
            (request.Collection == "sentinel-1" && !HasExpectedSentinelOneMode(feature)))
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

        double? cloud = null;
        if (request.Collection == "sentinel-2" &&
            (!IsOpticalProduct(sourceIdentifier) || !TryReadCloud(feature.GetProperty("properties"), out cloud)))
        {
            return false;
        }

        offer = new ProviderOffer(
            CreateOfferId(sourceIdentifier, request.Collection, acquiredAtUtc),
            request.Collection,
            sourceIdentifier,
            acquiredAtUtc,
            spatialContext!,
            cloud);
        return true;
    }

    internal static string OpticalProductKey(string id) =>
        id.EndsWith(".SAFE", StringComparison.Ordinal) ? id[..^5] : id;

    private static bool IsOpticalProduct(string id) =>
        id.StartsWith("S2", StringComparison.Ordinal) && id.Contains("_MSIL2A_", StringComparison.Ordinal);

    private static bool TryReadCloud(JsonElement properties, out double? cloud)
    {
        cloud = null;
        if (!properties.TryGetProperty("eo:cloud_cover", out var value) || value.ValueKind == JsonValueKind.Null)
        {
            return true;
        }

        if (value.ValueKind != JsonValueKind.Number || !value.TryGetDouble(out var number) ||
            !double.IsFinite(number) || number is < 0 or > 100)
        {
            return false;
        }

        cloud = number;
        return true;
    }

    private static bool HasExpectedSentinelOneMode(JsonElement feature) =>
        feature.TryGetProperty("properties", out var properties) &&
        properties.ValueKind == JsonValueKind.Object &&
        HasStringValue(properties, "sar:instrument_mode", "IW") &&
        HasStringValue(properties, "s1:polarization", "DV") &&
        HasStringValue(properties, "s1:resolution", "HIGH");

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

    private static string CreateOfferId(string sourceIdentifier, string collection, DateTimeOffset acquiredAtUtc)
    {
        if (collection == "sentinel-2")
        {
            var key = FormattableString.Invariant($"{sourceIdentifier}|{acquiredAtUtc:O}");
            return "cdse-s2-" + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        }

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
