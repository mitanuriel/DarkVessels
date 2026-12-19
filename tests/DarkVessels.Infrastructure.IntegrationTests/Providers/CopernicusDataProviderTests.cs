using System.Net;
using System.Text;
using System.Text.Json;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class CopernicusDataProviderTests
{
    private const string ClientId = "test-client-id";
    private const string ClientSecret = "TEST_SECRET_SENTINEL_6F2B";
    private const string AccessToken = "TEST_ACCESS_TOKEN_9D41";
    private static readonly DateTimeOffset ReferenceTime =
        new(2026, 11, 13, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("0")]
    [InlineData("100")]
    [InlineData("null")]
    [InlineData("12.5")]
    [InlineData("-1")]
    [InlineData("101")]
    [InlineData("\"bad\"")]
    public async Task OpticalSearch_UsesOnlyOpticalFieldsAndValidatesCloudPercentage(string cloud)
    {
        var requests = new List<CapturedRequest>();
        var body = """
            {"type":"FeatureCollection","features":[{"type":"Feature","collection":"sentinel-2-l2a",
            "id":"S2B_MSIL2A_TEST.SAFE","bbox":[10,56,10.01,56.01],
            "properties":{"datetime":"2024-09-17T05:43:21Z","eo:cloud_cover":CLOUD}}]}
            """.Replace("CLOUD", cloud, StringComparison.Ordinal);
        var handler = new RecordingHandler(requests, (r, _) => Task.FromResult(
            r.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""{"access_token":"test","expires_in":3600}""")
                : JsonResponse(body)));
        var request = new ProviderOfferSearchRequest(CreateAreaOfInterest(), CreateDateRange(), "sentinel-2", CreateBounds());
        var outcome = await CreateProvider(handler).FindOffersAsync(request);
        var payload = requests[1].Body!;
        Assert.Contains("sentinel-2-l2a", payload);
        Assert.Contains("properties.eo:cloud_cover", payload);
        Assert.DoesNotContain("filter", payload);
        Assert.DoesNotContain("sar:", payload);
        if (cloud is "-1" or "101" or "\"bad\"")
        {
            Assert.Equal(DiagnosticKind.MalformedResponse, Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
            return;
        }

        var offer = Assert.Single(Assert.IsType<ProviderOffersFound>(outcome).Offers);
        Assert.Equal("sentinel-2", offer.Collection);
        Assert.StartsWith("cdse-s2-", offer.OfferId);
        Assert.Equal(JsonSerializer.Deserialize<double?>(cloud), offer.TileCloudPercent);
    }

    [Theory]
    [InlineData(HttpStatusCode.OK, 5)]
    [InlineData(HttpStatusCode.OK, 0)]
    [InlineData(HttpStatusCode.RequestTimeout, 0)]
    public async Task OpticalSearch_OrdersAllCloudLevelsAndNeverFallsBack(HttpStatusCode status, int count)
    {
        double?[] cloud = [0, 15, 100, null, 52];
        var features = Enumerable.Range(0, count).Reverse().Select(index =>
        {
            var properties = new Dictionary<string, object> { ["datetime"] = "2024-09-17T05:43:21Z" };
            if (cloud[index] is double percent) properties["eo:cloud_cover"] = percent;
            return new
            {
                type = "Feature",
                collection = "sentinel-2-l2a",
                id = $"S2B_MSIL2A_TEST_{index}",
                bbox = new[] { 10, 56, 10.01, 56.01 },
                properties
            };
        });
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (r, _) => Task.FromResult(
            r.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""{"access_token":"test","expires_in":3600}""")
                : status == HttpStatusCode.OK
                    ? JsonResponse(JsonSerializer.Serialize(new { type = "FeatureCollection", features }))
                    : new HttpResponseMessage(status)));
        var request = new ProviderOfferSearchRequest(CreateAreaOfInterest(), CreateDateRange(), "sentinel-2", CreateBounds());
        var outcome = await CreateProvider(handler).FindOffersAsync(request);
        Assert.Equal(2, requests.Count);
        if (status == HttpStatusCode.RequestTimeout)
            Assert.Equal(DiagnosticKind.RequestTimedOut, Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
        else if (count == 0)
            Assert.IsType<ProviderNoOffers>(outcome);
        else
            Assert.Equal(cloud, Assert.IsType<ProviderOffersFound>(outcome).Offers.Select(o => o.TileCloudPercent));
    }

    [Fact]
    public async Task FindOffersAsync_UsesTheBoundedCatalogContractAndCachesTheAccessToken()
    {
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (request, _) => Task.FromResult(
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""
                    {"access_token":"TEST_ACCESS_TOKEN_9D41","expires_in":3600,"token_type":"Bearer"}
                    """)
                : JsonResponse(SingleOfferResponse)));
        var provider = CreateProvider(handler);
        var searchRequest = CreateSearchRequest();

        var firstOutcome = await provider.FindOffersAsync(searchRequest);
        var secondOutcome = await provider.FindOffersAsync(searchRequest);

        Assert.Equal(3, requests.Count);
        var tokenRequest = Assert.Single(requests, request =>
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal));
        Assert.Equal(HttpMethod.Post, tokenRequest.Method);
        Assert.Null(tokenRequest.AuthorizationScheme);
        Assert.Equal(
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = ClientId,
                ["client_secret"] = ClientSecret
            },
            ParseForm(tokenRequest.Body!));

        var catalogRequests = requests
            .Where(request => request.Uri.AbsolutePath.EndsWith("/catalog/v1/search", StringComparison.Ordinal))
            .ToArray();
        Assert.Equal(2, catalogRequests.Length);
        Assert.All(catalogRequests, request =>
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("Bearer", request.AuthorizationScheme);
            Assert.Equal(AccessToken, request.AuthorizationParameter);
            Assert.Equal("application/geo+json", request.Accept);
            AssertCatalogRequest(request.Body!, expectedLimit: 5);
        });

        var firstOffer = Assert.Single(Assert.IsType<ProviderOffersFound>(firstOutcome).Offers);
        var secondOffer = Assert.Single(Assert.IsType<ProviderOffersFound>(secondOutcome).Offers);
        Assert.Equal(firstOffer.OfferId, secondOffer.OfferId);
        Assert.StartsWith("cdse-s1-", firstOffer.OfferId, StringComparison.Ordinal);
        Assert.Equal("sentinel-1", firstOffer.Collection);
        Assert.Equal("S1A_IW_GRDH_1SDV_20240917T054321", firstOffer.SourceIdentifier);
        Assert.Equal(new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero), firstOffer.AcquiredAtUtc);
        Assert.Equal(10, firstOffer.SpatialContext.MinimumLongitude);
        Assert.Equal(56, firstOffer.SpatialContext.MinimumLatitude);
        Assert.Equal(10.01, firstOffer.SpatialContext.MaximumLongitude);
        Assert.Equal(56.01, firstOffer.SpatialContext.MaximumLatitude);

        var serializedOutcome = JsonSerializer.Serialize(firstOutcome, firstOutcome.GetType());
        Assert.DoesNotContain(ClientId, serializedOutcome, StringComparison.Ordinal);
        Assert.DoesNotContain(ClientSecret, serializedOutcome, StringComparison.Ordinal);
        Assert.DoesNotContain(AccessToken, serializedOutcome, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FindOffersAsync_WhenTheCatalogHasNoFeatures_ReturnsNoOffers()
    {
        var handler = CreateTokenThenCatalogHandler("""{"type":"FeatureCollection","features":[]}""");
        var provider = CreateProvider(handler);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.IsType<ProviderNoOffers>(outcome);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, DiagnosticKind.RequestRejected)]
    [InlineData(HttpStatusCode.Unauthorized, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.Forbidden, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.RequestTimeout, DiagnosticKind.RequestTimedOut)]
    [InlineData(HttpStatusCode.TooManyRequests, DiagnosticKind.RateLimited)]
    [InlineData(HttpStatusCode.TemporaryRedirect, DiagnosticKind.RequestRejected)]
    [InlineData(HttpStatusCode.InternalServerError, DiagnosticKind.ProviderUnavailable)]
    public async Task FindOffersAsync_WhenTheCatalogRejectsTheRequest_ReturnsOnlyTheClosedFailure(
        HttpStatusCode statusCode,
        DiagnosticKind expectedKind)
    {
        var handler = CreateTokenThenCatalogHandler("raw provider detail must not escape", statusCode);
        var provider = CreateProvider(handler);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var failure = Assert.IsType<ProviderOfferSearchFailure>(outcome);
        Assert.Equal(expectedKind, failure.Kind);
        var serializedOutcome = JsonSerializer.Serialize(failure);
        Assert.DoesNotContain("raw provider detail", serializedOutcome, StringComparison.Ordinal);
        Assert.DoesNotContain(ClientSecret, serializedOutcome, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.Unauthorized, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.Forbidden, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.TooManyRequests, DiagnosticKind.RateLimited)]
    [InlineData(HttpStatusCode.TemporaryRedirect, DiagnosticKind.RequestRejected)]
    [InlineData(HttpStatusCode.BadGateway, DiagnosticKind.ProviderUnavailable)]
    public async Task FindOffersAsync_WhenTheTokenEndpointRejectsTheRequest_DoesNotContactTheCatalog(
        HttpStatusCode statusCode,
        DiagnosticKind expectedKind)
    {
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (_, _) => Task.FromResult(
            new HttpResponseMessage(statusCode)
            {
                Content = new StringContent("raw authentication detail")
            }));
        var provider = CreateProvider(handler);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var failure = Assert.IsType<ProviderOfferSearchFailure>(outcome);
        Assert.Equal(expectedKind, failure.Kind);
        Assert.Single(requests);
        Assert.EndsWith("/token", requests[0].Uri.AbsolutePath, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("{}")]
    [InlineData("{\"access_token\":\"\",\"expires_in\":3600}")]
    [InlineData("{\"access_token\":\"unsafe token\",\"expires_in\":3600}")]
    [InlineData("{\"access_token\":\"token\",\"expires_in\":0}")]
    public async Task FindOffersAsync_WhenTheTokenResponseIsMalformed_FailsClosed(string responseBody)
    {
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (_, _) => Task.FromResult(JsonResponse(responseBody)));
        var provider = CreateProvider(handler);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
        Assert.Single(requests);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("{}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"NotAFeature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"unsafe id\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,9,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"not-a-date\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"EW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DH\",\"s1:resolution\":\"HIGH\"}}]}")]
    [InlineData("{\"type\":\"FeatureCollection\",\"features\":[{\"type\":\"Feature\",\"collection\":\"sentinel-1-grd\",\"id\":\"S1\",\"bbox\":[10,56,10.01,56.01],\"properties\":{\"datetime\":\"2024-09-17T05:43:21Z\",\"sar:instrument_mode\":\"IW\",\"s1:polarization\":\"DV\",\"s1:resolution\":\"MEDIUM\"}}]}")]
    public async Task FindOffersAsync_WhenTheCatalogResponseIsMalformed_FailsClosed(string responseBody)
    {
        var provider = CreateProvider(CreateTokenThenCatalogHandler(responseBody));

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
    }

    [Fact]
    public async Task FindOffersAsync_WhenTheCatalogResponseExceedsTheLimit_FailsClosed()
    {
        var oversizedBody = new string('x', 1024 * 1024 + 1);
        var provider = CreateProvider(CreateTokenThenCatalogHandler(oversizedBody));

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
    }

    [Fact]
    public async Task FindOffersAsync_WhenCatalogReturnsAThreeDimensionalBbox_UsesItsHorizontalExtent()
    {
        var response = """
            {
              "type": "FeatureCollection",
              "features": [{
                "type": "Feature",
                "collection": "sentinel-1-grd",
                "id": "S1A_IW_GRDH_1SDV_20240917T054321",
                "bbox": [10.0, 56.0, -100.0, 10.01, 56.01, 100.0],
                "properties": {
                  "datetime": "2024-09-17T05:43:21Z",
                  "sar:instrument_mode": "IW",
                  "s1:polarization": "DV",
                  "s1:resolution": "HIGH"
                }
              }]
            }
            """;
        var provider = CreateProvider(CreateTokenThenCatalogHandler(response));

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var offer = Assert.Single(Assert.IsType<ProviderOffersFound>(outcome).Offers);
        Assert.Equal(10, offer.SpatialContext.MinimumLongitude);
        Assert.Equal(56, offer.SpatialContext.MinimumLatitude);
        Assert.Equal(10.01, offer.SpatialContext.MaximumLongitude);
        Assert.Equal(56.01, offer.SpatialContext.MaximumLatitude);
    }

    [Theory]
    [InlineData("sentinel-2-l2a", 10.0, 56.0, 10.01, 56.01)]
    [InlineData("sentinel-1-grd", 20.0, 60.0, 20.01, 60.01)]
    public async Task FindOffersAsync_WhenCatalogMetadataIsOutsideTheTrustedQuery_FailsClosed(
        string collection,
        double minimumLongitude,
        double minimumLatitude,
        double maximumLongitude,
        double maximumLatitude)
    {
        var response = FormattableString.Invariant($$"""
            {
              "type": "FeatureCollection",
              "features": [{
                "type": "Feature",
                "collection": "{{collection}}",
                "id": "S1A_IW_GRDH_1SDV_20240917T054321",
                "bbox": [{{minimumLongitude}}, {{minimumLatitude}}, {{maximumLongitude}}, {{maximumLatitude}}],
                "properties": {
                  "datetime": "2024-09-17T05:43:21Z",
                  "sar:instrument_mode": "IW",
                  "s1:polarization": "DV",
                  "s1:resolution": "HIGH"
                }
              }]
            }
            """);
        var provider = CreateProvider(CreateTokenThenCatalogHandler(response));

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
    }

    [Theory]
    [InlineData("sentinel-1", 513)]
    [InlineData("sentinel-2", 513)]
    [InlineData("sentinel-2", 512)]
    public async Task FindOffersAsync_EnforcesPositionLimitIncludingClosingPoint(string collection, int count)
    {
        var positions = Enumerable.Range(0, count - 1)
            .Select(index =>
            {
                var angle = index * 2 * Math.PI / (count - 1);
                return new Wgs84Position(
                    10 + (0.001 * Math.Cos(angle)),
                    56 + (0.001 * Math.Sin(angle)));
            })
            .ToList();
        positions.Add(positions[0]);
        var area = Wgs84PolygonInput.TryCreate(positions).Value ??
            throw new InvalidOperationException("The complexity fixture must be structurally valid.");
        var requests = new List<CapturedRequest>();
        var provider = CreateProvider(new RecordingHandler(requests, (r, _) => Task.FromResult(
            r.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""{"access_token":"test","expires_in":3600}""")
                : JsonResponse("""{"type":"FeatureCollection","features":[]}"""))));

        var outcome = await provider.FindOffersAsync(new ProviderOfferSearchRequest(
            area,
            CreateDateRange(),
            collection,
            CreateBounds()));
        if (count == 512)
        {
            Assert.IsType<ProviderNoOffers>(outcome);
            Assert.Equal(2, requests.Count);
            Assert.InRange(Encoding.UTF8.GetByteCount(requests[1].Body!), 1, 65536);
            return;
        }

        Assert.Equal(
            DiagnosticKind.RequestRejected,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
        Assert.Empty(requests);
    }

    [Fact]
    public async Task FindOffersAsync_WhenTheBoundedRequestTimesOut_ReturnsTimedOut()
    {
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return JsonResponse("{}");
        });
        var provider = CreateProvider(handler);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest(TimeSpan.FromMilliseconds(25)));

        Assert.Equal(
            DiagnosticKind.RequestTimedOut,
            Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
    }

    [Fact]
    public async Task FindOffersAsync_WhenTheCallerCancels_PropagatesCancellation()
    {
        var handler = new RecordingHandler([], async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return JsonResponse("{}");
        });
        var provider = CreateProvider(handler);
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            provider.FindOffersAsync(CreateSearchRequest(), cancellation.Token));
    }

    [Fact]
    public async Task FindOffersAsync_WhenTheCachedTokenReachesItsRefreshWindow_RequestsANewToken()
    {
        var timeProvider = new MutableTimeProvider(ReferenceTime);
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (request, _) => Task.FromResult(
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""{"access_token":"TEST_ACCESS_TOKEN_9D41","expires_in":120}""")
                : JsonResponse(SingleOfferResponse)));
        var provider = CreateProvider(handler, timeProvider);

        await provider.FindOffersAsync(CreateSearchRequest());
        timeProvider.Advance(TimeSpan.FromSeconds(61));
        await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(2, requests.Count(request =>
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task FindOffersAsync_WhenCatalogRejectsACachedToken_RefreshesItOnTheNextCall()
    {
        var tokenCalls = 0;
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, (request, _) =>
        {
            if (request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal))
            {
                tokenCalls++;
                return Task.FromResult(JsonResponse(
                    $$"""{"access_token":"token-{{tokenCalls}}","expires_in":3600}"""));
            }

            return Task.FromResult(
                string.Equals(request.AuthorizationParameter, "token-1", StringComparison.Ordinal)
                    ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                    : JsonResponse(SingleOfferResponse));
        });
        var provider = CreateProvider(handler);

        var firstOutcome = await provider.FindOffersAsync(CreateSearchRequest());
        var secondOutcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Equal(
            DiagnosticKind.AuthenticationOrConfiguration,
            Assert.IsType<ProviderOfferSearchFailure>(firstOutcome).Kind);
        Assert.IsType<ProviderOffersFound>(secondOutcome);
        Assert.Equal(2, tokenCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhilePreviewAcquisitionIsNotImplemented_FailsWithoutNetworkContact()
    {
        var requests = new List<CapturedRequest>();
        var provider = CreateProvider(new RecordingHandler(requests, (_, _) =>
            throw new InvalidOperationException("No HTTP request was expected.")));
        var searchOutcome = Assert.IsType<ProviderOffersFound>(
            await CreateProvider(CreateTokenThenCatalogHandler(SingleOfferResponse))
                .FindOffersAsync(CreateSearchRequest()));

        var outcome = await provider.AcquireAsync(new ProviderAcquisitionRequest(
            Assert.Single(searchOutcome.Offers),
            CreateAreaOfInterest(),
            CreateDateRange(),
            CreateBounds()));

        Assert.Equal(
            DiagnosticKind.AuthenticationOrConfiguration,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Empty(requests);
    }

    private const string SingleOfferResponse = """
        {
          "type": "FeatureCollection",
          "features": [
            {
              "type": "Feature",
              "collection": "sentinel-1-grd",
              "id": "S1A_IW_GRDH_1SDV_20240917T054321",
              "bbox": [10.0, 56.0, 10.01, 56.01],
              "properties": {
                "datetime": "2024-09-17T05:43:21Z",
                "sar:instrument_mode": "IW",
                "s1:polarization": "DV",
                "s1:resolution": "HIGH"
              }
            }
          ]
        }
        """;

    private static CopernicusDataProvider CreateProvider(
        HttpMessageHandler handler,
        TimeProvider? timeProvider = null) =>
        new(
            new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan },
            ClientId,
            ClientSecret,
            timeProvider ?? new MutableTimeProvider(ReferenceTime));

    private static RecordingHandler CreateTokenThenCatalogHandler(
        string catalogBody,
        HttpStatusCode catalogStatusCode = HttpStatusCode.OK)
    {
        var requests = new List<CapturedRequest>();
        return new RecordingHandler(requests, (request, _) => Task.FromResult(
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse("""{"access_token":"TEST_ACCESS_TOKEN_9D41","expires_in":3600}""")
                : new HttpResponseMessage(catalogStatusCode)
                {
                    Content = new StringContent(catalogBody, Encoding.UTF8, "application/json")
                }));
    }

    private static ProviderOfferSearchRequest CreateSearchRequest(
        TimeSpan? offerSearchTimeout = null) =>
        new(
            CreateAreaOfInterest(),
            CreateDateRange(),
            "sentinel-1",
            CreateBounds(offerSearchTimeout));

    private static ProviderRequestBounds CreateBounds(TimeSpan? offerSearchTimeout = null) =>
        new(
            maximumOffersPerSelection: 5,
            offerSearchTimeout ?? TimeSpan.FromSeconds(20),
            acquisitionTimeout: TimeSpan.FromSeconds(90),
            maximumPreviewWidthPixels: 1024,
            maximumPreviewHeightPixels: 1024,
            maximumPreviewBytes: 2 * 1024 * 1024);

    private static Wgs84PolygonInput CreateAreaOfInterest()
    {
        var result = Wgs84PolygonInput.TryCreate(
        [
            new Wgs84Position(10, 56),
            new Wgs84Position(10.01, 56),
            new Wgs84Position(10.01, 56.01),
            new Wgs84Position(10, 56.01),
            new Wgs84Position(10, 56)
        ]);

        return Assert.IsType<Wgs84PolygonInput>(result.Value);
    }

    private static DateRange CreateDateRange()
    {
        var result = DateRange.TryCreate(
            new DateOnly(2024, 9, 9),
            new DateOnly(2024, 10, 9),
            new DateRangeLimit(31));

        return Assert.IsType<DateRange>(result.Value);
    }

    private static void AssertCatalogRequest(string requestBody, int expectedLimit)
    {
        using var document = JsonDocument.Parse(requestBody);
        var root = document.RootElement;
        Assert.Equal("sentinel-1-grd", root.GetProperty("collections")[0].GetString());
        Assert.Equal(
            "2024-09-09T00:00:00Z/2024-10-09T23:59:59.9999999Z",
            root.GetProperty("datetime").GetString());
        Assert.Equal(expectedLimit, root.GetProperty("limit").GetInt32());
        Assert.Equal(
            "sar:instrument_mode='IW' and s1:polarization='DV' and s1:resolution='HIGH'",
            root.GetProperty("filter").GetString());

        var intersects = root.GetProperty("intersects");
        Assert.Equal("Polygon", intersects.GetProperty("type").GetString());
        var ring = intersects.GetProperty("coordinates")[0];
        Assert.Equal(5, ring.GetArrayLength());
        Assert.Equal(10, ring[0][0].GetDouble());
        Assert.Equal(56, ring[0][1].GetDouble());
        Assert.Equal(10, ring[4][0].GetDouble());
        Assert.Equal(56, ring[4][1].GetDouble());

        var fields = root.GetProperty("fields");
        Assert.Equal(
            [
                "type",
                "id",
                "collection",
                "bbox",
                "properties.datetime",
                "properties.sar:instrument_mode",
                "properties.s1:polarization",
                "properties.s1:resolution"
            ],
            fields.GetProperty("include").EnumerateArray().Select(item => item.GetString()!).ToArray());
        Assert.Equal(
            ["geometry", "links", "assets"],
            fields.GetProperty("exclude").EnumerateArray().Select(item => item.GetString()!).ToArray());
    }

    private static Dictionary<string, string> ParseForm(string body) =>
        body.Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Select(part => part.Split('=', 2))
            .ToDictionary(
                pair => DecodeFormValue(pair[0]),
                pair => DecodeFormValue(pair[1]),
                StringComparer.Ordinal);

    private static string DecodeFormValue(string value) =>
        Uri.UnescapeDataString(value.Replace('+', ' '));

    private static HttpResponseMessage JsonResponse(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    private sealed record CapturedRequest(
        HttpMethod Method,
        Uri Uri,
        string? Body,
        string? AuthorizationScheme,
        string? AuthorizationParameter,
        string? Accept);

    private sealed class RecordingHandler(
        List<CapturedRequest> requests,
        Func<CapturedRequest, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var captured = new CapturedRequest(
                request.Method,
                request.RequestUri ?? throw new InvalidOperationException("Request URI is required."),
                request.Content is null
                    ? null
                    : await request.Content.ReadAsStringAsync(cancellationToken),
                request.Headers.Authorization?.Scheme,
                request.Headers.Authorization?.Parameter,
                request.Headers.Accept.SingleOrDefault()?.MediaType);
            requests.Add(captured);
            return await responder(captured, cancellationToken);
        }
    }

    private sealed class MutableTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        private DateTimeOffset _utcNow = utcNow;

        public override DateTimeOffset GetUtcNow() => _utcNow;

        public void Advance(TimeSpan duration) => _utcNow += duration;
    }
}
