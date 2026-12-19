using System.Formats.Tar;
using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class CopernicusProcessAcquisitionTests
{
    private const string ClientId = "test-client-id";
    private const string ClientSecret = "TEST_SECRET_SENTINEL_6F2B";
    private const string AccessToken = "TEST_ACCESS_TOKEN_9D41";
    private const string SourceIdentifier = "S1A_IW_GRDH_1SDV_20240917T054321";
    private static readonly DateTimeOffset AcquiredAtUtc =
        new(2024, 9, 17, 5, 43, 21, TimeSpan.Zero);
    private static readonly DateTimeOffset ReferenceTime =
        new(2026, 11, 13, 10, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("S2B_MSIL2A_TEST.SAFE", true)]
    [InlineData("S2B_MSIL2A_TEST", true)]
    [InlineData("S2B_MSIL2A_OTHER.SAFE", false)]
    public async Task OpticalPreview_RequiresSelectedProductAndUsesRgb(string returnedId, bool matches)
    {
        var requests = new List<CapturedRequest>();
        var store = new RecordingPreviewStore();
        var handler = TokenThenProcessHandler(requests,
            _ => TarResponse(CreateProcessArchive(CreateMetadata(returnedId, AcquiredAtUtc))));
        var offer = new ProviderOffer("test", "sentinel-2", "S2B_MSIL2A_TEST.SAFE", AcquiredAtUtc,
            new OfferSpatialContext(10, 56, 10.01, 56.01));
        var outcome = await CreateProvider(handler, store).AcquireAsync(CreateAcquisitionRequest(offer));
        var body = requests[1].Body!;
        Assert.Contains("sentinel-2-l2a", body);
        Assert.Contains("sentinel2ProductId", body);
        Assert.Contains("B04", body);
        Assert.DoesNotContain("polarization", body);
        Assert.DoesNotContain("backCoeff", body);
        if (matches)
        {
            Assert.Contains("Sentinel-2", Assert.IsType<ProviderAcquisitionSucceeded>(outcome).ProcessingSummary);
            Assert.Equal(1, store.StoreCalls);
        }
        else
        {
            Assert.Equal(DiagnosticKind.MalformedResponse, Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
            Assert.Equal(0, store.StoreCalls);
        }
    }

    [Theory]
    [InlineData("mixed")]
    [InlineData("wrong-time")]
    [InlineData("no-coverage")]
    public async Task OpticalPreview_UnverifiedOrEmptyScenePublishesNothing(string scenario)
    {
        const string product = "S2B_MSIL2A_TEST";
        var metadata = scenario switch
        {
            "mixed" => """
                {"products":[{"sourceIdentifier":"S2B_MSIL2A_TEST","acquiredAtUtc":"2024-09-17T05:43:21Z"},
                {"sourceIdentifier":"S2B_MSIL2A_OTHER","acquiredAtUtc":"2024-09-17T05:43:21Z"}],"hasValidData":true}
                """,
            "wrong-time" => CreateMetadata(product, AcquiredAtUtc.AddSeconds(1)),
            _ => CreateMetadata(product, AcquiredAtUtc, hasValidData: false)
        };
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(TokenThenProcessHandler([], _ => TarResponse(CreateProcessArchive(metadata))), store);
        var offer = new ProviderOffer("test", "sentinel-2", product, AcquiredAtUtc,
            new OfferSpatialContext(10, 56, 10.01, 56.01));
        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest(offer));
        if (scenario == "no-coverage")
            Assert.IsType<ProviderAcquisitionNoData>(outcome);
        else
            Assert.Equal(DiagnosticKind.MalformedResponse, Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_AtAoiPositionLimit_SendsTheCompleteRing()
    {
        var area = CopernicusAoiFixture.CreateRing(distinctPositions: 511);
        var requests = new List<CapturedRequest>();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                requests,
                _ => TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)))),
            new RecordingPreviewStore());

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest(area: area));

        Assert.IsType<ProviderAcquisitionSucceeded>(outcome);
        var process = Assert.Single(requests, request => request.Uri.AbsolutePath == "/process/v1");
        using var body = JsonDocument.Parse(process.Body!);
        var bounds = body.RootElement.GetProperty("input").GetProperty("bounds");
        CopernicusAoiFixture.AssertAtLimit(area, bounds.GetProperty("geometry"));
    }

    [Fact]
    public async Task AcquireAsync_AboveAoiPositionLimit_RejectsBeforeHttpOrStorage()
    {
        var area = CopernicusAoiFixture.CreateRing(distinctPositions: 512);
        var requests = new List<CapturedRequest>();
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            new RecordingHandler(requests, _ =>
                throw new InvalidOperationException("No HTTP request was expected.")),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest(area: area));

        Assert.Equal(
            DiagnosticKind.RequestRejected,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Empty(requests);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_UsesBoundedProcessRequestAndStoresOnlyTheValidatedPng()
    {
        var requests = new List<CapturedRequest>();
        var store = new RecordingPreviewStore();
        var handler = TokenThenProcessHandler(
            requests,
            _ => TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc))));
        var provider = CreateProvider(handler, store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        var success = Assert.IsType<ProviderAcquisitionSucceeded>(outcome);
        Assert.StartsWith("cdse-preview-", success.ResultId, StringComparison.Ordinal);
        Assert.Equal(SourceIdentifier, success.SourceIdentifier);
        Assert.Equal(AcquiredAtUtc, success.AcquiredAtUtc);
        Assert.Equal(store.StoredPreview.PreviewReference, success.PreviewReference);
        Assert.Equal("image/png", success.ContentType);
        Assert.Equal(store.StoredContent!.LongLength, success.PreviewByteCount);
        Assert.Equal(
            "Rendered Sentinel-1 GRD preview. No vessel-detection analysis was performed.",
            success.ProcessingSummary);

        Assert.Equal(2, requests.Count);
        Assert.EndsWith("/token", requests[0].Uri.AbsolutePath, StringComparison.Ordinal);
        var processRequest = requests[1];
        Assert.Equal("/process/v1", processRequest.Uri.AbsolutePath);
        Assert.Equal(HttpMethod.Post, processRequest.Method);
        Assert.Equal("Bearer", processRequest.AuthorizationScheme);
        Assert.Equal(AccessToken, processRequest.AuthorizationParameter);
        Assert.Equal("application/x-tar", processRequest.Accept);
        Assert.Equal("application/json", processRequest.ContentType);
        AssertProcessRequest(processRequest.Body!);

        Assert.Equal(1, store.StoreCalls);
        Assert.NotNull(store.StoredContent);
        Assert.Equal("image/png", store.StorageRequest!.ContentType);
        Assert.Equal(256, store.StorageRequest.ExpectedWidth);
        Assert.Equal(256, store.StorageRequest.ExpectedHeight);
        Assert.Equal(2 * 1024 * 1024, store.StorageRequest.MaximumBytes);
        Assert.DoesNotContain(ClientId, JsonSerializer.Serialize(success), StringComparison.Ordinal);
        Assert.DoesNotContain(ClientSecret, JsonSerializer.Serialize(success), StringComparison.Ordinal);
        Assert.DoesNotContain(AccessToken, JsonSerializer.Serialize(success), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AcquireAsync_WhenMetadataContainsNoProducts_ReturnsNoDataWithoutStoringPreview()
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => TarResponse(CreateProcessArchive("{\"products\":[],\"hasValidData\":false}"))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.IsType<ProviderAcquisitionNoData>(outcome);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenProcessReturnsUndocumentedNoContent_FailsClosed()
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => new HttpResponseMessage(HttpStatusCode.NoContent)),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenSelectedProductHasNoValidPixels_ReturnsNoDataWithoutStorage()
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => TarResponse(CreateProcessArchive(
                    CreateMetadata(SourceIdentifier, AcquiredAtUtc, hasValidData: false)))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.IsType<ProviderAcquisitionNoData>(outcome);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenMetadataClaimsValidPixelsWithoutAProduct_FailsClosed()
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => TarResponse(CreateProcessArchive("{\"products\":[],\"hasValidData\":true}"))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest, DiagnosticKind.RequestRejected)]
    [InlineData(HttpStatusCode.Unauthorized, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.Forbidden, DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(HttpStatusCode.RequestTimeout, DiagnosticKind.RequestTimedOut)]
    [InlineData(HttpStatusCode.TooManyRequests, DiagnosticKind.RateLimited)]
    [InlineData(HttpStatusCode.TemporaryRedirect, DiagnosticKind.RequestRejected)]
    [InlineData(HttpStatusCode.InternalServerError, DiagnosticKind.ProviderUnavailable)]
    public async Task AcquireAsync_WhenProcessRejectsRequest_ReturnsOnlyClosedFailure(
        HttpStatusCode statusCode,
        DiagnosticKind expectedKind)
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => new HttpResponseMessage(statusCode)
                {
                    Content = new StringContent("raw process detail TEST_SECRET_SENTINEL_6F2B")
                }),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        var failure = Assert.IsType<ProviderAcquisitionFailure>(outcome);
        Assert.Equal(expectedKind, failure.Kind);
        Assert.DoesNotContain("raw process detail", JsonSerializer.Serialize(failure), StringComparison.Ordinal);
        Assert.DoesNotContain(ClientSecret, JsonSerializer.Serialize(failure), StringComparison.Ordinal);
        Assert.Equal(0, store.StoreCalls);
    }

    [Theory]
    [InlineData("text/plain")]
    [InlineData("image/png")]
    [InlineData("application/json")]
    public async Task AcquireAsync_WhenSuccessfulResponseHasWrongContentType_FailsClosed(string contentType)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)))
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(TokenThenProcessHandler([], _ => response), store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Theory]
    [InlineData("not-json")]
    [InlineData("{}")]
    [InlineData("{\"products\":{}}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"unsafe id\",\"acquiredAtUtc\":\"2024-09-17T05:43:21Z\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"OTHER_PRODUCT\",\"acquiredAtUtc\":\"2024-09-17T05:43:21Z\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"S1A_IW_GRDH_1SDV_20240917T054321\",\"acquiredAtUtc\":\"not-a-date\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"S1A_IW_GRDH_1SDV_20240917T054321\",\"acquiredAtUtc\":\"2024-09-17T05:43:21\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"S1A_IW_GRDH_1SDV_20240917T054321\",\"acquiredAtUtc\":\"2024-09-17T07:43:21+02:00\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"S1A_IW_GRDH_1SDV_20240917T054321\",\"acquiredAtUtc\":\"2024-09-17T05:44:21Z\"}],\"hasValidData\":true}")]
    [InlineData("{\"products\":[{\"sourceIdentifier\":\"S1A_IW_GRDH_1SDV_20240917T054321\",\"acquiredAtUtc\":\"2024-11-01T05:43:21Z\"}],\"hasValidData\":true}")]
    public async Task AcquireAsync_WhenProcessMetadataIsMalformedOrDoesNotMatchSelectedOffer_FailsClosed(
        string metadata)
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler([], _ => TarResponse(CreateProcessArchive(metadata))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenArchiveContainsAnotherProductAlongsideSelectedOffer_FailsClosed()
    {
        var metadata = $$"""
            {"products":[
              {"sourceIdentifier":"{{SourceIdentifier}}","acquiredAtUtc":"2024-09-17T05:43:21Z"},
              {"sourceIdentifier":"S1A_OTHER_PRODUCT","acquiredAtUtc":"2024-09-17T05:44:21Z"}
            ],"hasValidData":true}
            """;
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler([], _ => TarResponse(CreateProcessArchive(metadata))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Theory]
    [InlineData(false, true, false, false)]
    [InlineData(true, false, false, false)]
    [InlineData(true, true, true, false)]
    [InlineData(true, true, false, true)]
    public async Task AcquireAsync_WhenArchiveShapeIsUnsafeOrIncomplete_FailsClosed(
        bool includePreview,
        bool includeMetadata,
        bool includeExtra,
        bool duplicatePreview)
    {
        var archive = CreateProcessArchive(
            CreateMetadata(SourceIdentifier, AcquiredAtUtc),
            includePreview,
            includeMetadata,
            includeExtra,
            duplicatePreview);
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(TokenThenProcessHandler([], _ => TarResponse(archive)), store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Theory]
    [InlineData("path-entry")]
    [InlineData("symbolic-link")]
    [InlineData("duplicate-metadata")]
    [InlineData("malformed-tar")]
    [InlineData("oversized-metadata")]
    [InlineData("oversized-declared-entry")]
    public async Task AcquireAsync_WhenArchiveContainsHostileMembers_FailsClosed(string archiveKind)
    {
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(
            TokenThenProcessHandler([], _ => TarResponse(CreateHostileProcessArchive(archiveKind))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenArchiveExceedsConfiguredByteLimit_FailsClosedBeforeStorage()
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(new byte[(2 * 1024 * 1024) + 1])
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-tar");
        var store = new RecordingPreviewStore();
        var provider = CreateProvider(TokenThenProcessHandler([], _ => response), store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(0, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenStoreRejectsValidatedPreview_FailsClosed()
    {
        var store = new RecordingPreviewStore { RejectWrite = true };
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.MalformedResponse,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Equal(1, store.StoreCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenStoreReturnsUnsafeMetadata_FailsClosed()
    {
        var unsafeStoredPreviews = new StoredProviderPreview[]
        {
            new(null!, "image/png", 69, 1, 1),
            new("file:///tmp/preview.png", "image/png", 69, 1, 1),
            new($"preview://v1/{new string('A', 64)}.png", "image/png", 69, 1, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/jpeg", 69, 1, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", 0, 1, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", (2 * 1024 * 1024) + 1, 1, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", 69, 1, 256),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", 69, 256, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", 69, 257, 1),
            new($"preview://v1/{new string('a', 64)}.png", "image/png", 69, 1, 257)
        };

        foreach (var unsafeStoredPreview in unsafeStoredPreviews)
        {
            var store = new RecordingPreviewStore { ReturnedPreview = unsafeStoredPreview };
            var provider = CreateProvider(
                TokenThenProcessHandler(
                    [],
                    _ => TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)))),
                store);

            var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

            Assert.Equal(
                DiagnosticKind.MalformedResponse,
                Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
            Assert.Equal(1, store.StoreCalls);
        }
    }

    [Fact]
    public async Task AcquireAsync_WhenStoreIsUnavailable_ReturnsClosedUnavailableFailure()
    {
        var store = new RecordingPreviewStore { WriteException = new IOException("local root path") };
        var provider = CreateProvider(
            TokenThenProcessHandler(
                [],
                _ => TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)))),
            store);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.ProviderUnavailable,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
    }

    [Fact]
    public async Task AcquireAsync_WhenCachedTokenIsRejected_RefreshesItOnNextCall()
    {
        var tokenCalls = 0;
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, request =>
        {
            if (request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal))
            {
                tokenCalls++;
                return JsonResponse($$"""{"access_token":"token-{{tokenCalls}}","expires_in":3600}""");
            }

            return string.Equals(request.AuthorizationParameter, "token-1", StringComparison.Ordinal)
                ? new HttpResponseMessage(HttpStatusCode.Unauthorized)
                : TarResponse(CreateProcessArchive(CreateMetadata(SourceIdentifier, AcquiredAtUtc)));
        });
        var provider = CreateProvider(handler, new RecordingPreviewStore());

        var first = await provider.AcquireAsync(CreateAcquisitionRequest());
        var second = await provider.AcquireAsync(CreateAcquisitionRequest());

        Assert.Equal(
            DiagnosticKind.AuthenticationOrConfiguration,
            Assert.IsType<ProviderAcquisitionFailure>(first).Kind);
        Assert.IsType<ProviderAcquisitionSucceeded>(second);
        Assert.Equal(2, tokenCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenBoundedRequestTimesOut_ReturnsTimedOut()
    {
        var requests = new List<CapturedRequest>();
        var handler = new RecordingHandler(requests, async (request, cancellationToken) =>
        {
            if (request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal))
            {
                return JsonResponse($$"""{"access_token":"{{AccessToken}}","expires_in":3600}""");
            }

            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return TarResponse([]);
        });
        var provider = CreateProvider(handler, new RecordingPreviewStore());

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest(
            acquisitionTimeout: TimeSpan.FromMilliseconds(25)));

        Assert.Equal(
            DiagnosticKind.RequestTimedOut,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
    }

    [Fact]
    public async Task AcquireAsync_WhenCallerCancels_PropagatesCancellation()
    {
        var handler = new RecordingHandler([], async (_, cancellationToken) =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return JsonResponse("{}");
        });
        var provider = CreateProvider(handler, new RecordingPreviewStore());
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            provider.AcquireAsync(CreateAcquisitionRequest(), cancellation.Token));
    }

    [Theory]
    [InlineData(2024, 11, 1, 10.0, 56.0, 10.01, 56.01)]
    [InlineData(2024, 9, 17, 20.0, 60.0, 20.01, 60.01)]
    public async Task AcquireAsync_WhenSelectedOfferIsOutsideTrustedRequest_RejectsBeforeHttp(
        int year,
        int month,
        int day,
        double minimumLongitude,
        double minimumLatitude,
        double maximumLongitude,
        double maximumLatitude)
    {
        var requests = new List<CapturedRequest>();
        var provider = CreateProvider(
            new RecordingHandler(requests, _ =>
                throw new InvalidOperationException("No HTTP request was expected.")),
            new RecordingPreviewStore());
        var acquiredAtUtc = new DateTimeOffset(year, month, day, 5, 43, 21, TimeSpan.Zero);
        var offer = CreateOffer(
            acquiredAtUtc,
            new OfferSpatialContext(
                minimumLongitude,
                minimumLatitude,
                maximumLongitude,
                maximumLatitude));

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest(offer: offer));

        Assert.Equal(
            DiagnosticKind.RequestRejected,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Empty(requests);
    }

    [Theory]
    [InlineData(255, 256)]
    [InlineData(256, 255)]
    public async Task AcquireAsync_WhenBoundsCannotAdmitFixedPreview_RejectsBeforeHttp(
        int maximumWidth,
        int maximumHeight)
    {
        var requests = new List<CapturedRequest>();
        var provider = CreateProvider(
            new RecordingHandler(requests, _ =>
                throw new InvalidOperationException("No HTTP request was expected.")),
            new RecordingPreviewStore());
        var defaultRequest = CreateAcquisitionRequest();
        var request = new ProviderAcquisitionRequest(
            defaultRequest.Offer,
            defaultRequest.AreaOfInterest,
            defaultRequest.DateRange,
            new ProviderRequestBounds(
                maximumOffersPerSelection: 1,
                offerSearchTimeout: TimeSpan.FromSeconds(20),
                acquisitionTimeout: TimeSpan.FromSeconds(90),
                maximumPreviewWidthPixels: maximumWidth,
                maximumPreviewHeightPixels: maximumHeight,
                maximumPreviewBytes: 2 * 1024 * 1024));

        var outcome = await provider.AcquireAsync(request);

        Assert.Equal(
            DiagnosticKind.RequestRejected,
            Assert.IsType<ProviderAcquisitionFailure>(outcome).Kind);
        Assert.Empty(requests);
    }

    private static CopernicusDataProvider CreateProvider(
        HttpMessageHandler handler,
        IProviderPreviewStore previewStore) =>
        new(
            new HttpClient(handler) { Timeout = Timeout.InfiniteTimeSpan },
            ClientId,
            ClientSecret,
            TimeProvider.System,
            previewStore);

    private static ProviderAcquisitionRequest CreateAcquisitionRequest(
        ProviderOffer? offer = null,
        TimeSpan? acquisitionTimeout = null,
        Wgs84PolygonInput? area = null) =>
        new(
            offer ?? CreateOffer(),
            area ?? CreateAreaOfInterest(),
            CreateDateRange(),
            new ProviderRequestBounds(
                maximumOffersPerSelection: 1,
                offerSearchTimeout: TimeSpan.FromSeconds(20),
                acquisitionTimeout ?? TimeSpan.FromSeconds(90),
                maximumPreviewWidthPixels: 1024,
                maximumPreviewHeightPixels: 1024,
                maximumPreviewBytes: 2 * 1024 * 1024));

    private static ProviderOffer CreateOffer(
        DateTimeOffset? acquiredAtUtc = null,
        OfferSpatialContext? spatialContext = null) =>
        new(
            "cdse-s1-offer",
            "sentinel-1",
            SourceIdentifier,
            acquiredAtUtc ?? AcquiredAtUtc,
            spatialContext ?? new OfferSpatialContext(10, 56, 10.01, 56.01));

    private static Wgs84PolygonInput CreateAreaOfInterest() =>
        Wgs84PolygonInput.TryCreate(
        [
            new Wgs84Position(10, 56),
            new Wgs84Position(10.01, 56),
            new Wgs84Position(10.01, 56.01),
            new Wgs84Position(10, 56.01),
            new Wgs84Position(10, 56)
        ]).Value ?? throw new InvalidOperationException("The acquisition AOI must be valid.");

    private static DateRange CreateDateRange() =>
        DateRange.TryCreate(
            new DateOnly(2024, 9, 9),
            new DateOnly(2024, 10, 9),
            new DateRangeLimit(31)).Value ??
        throw new InvalidOperationException("The acquisition date range must be valid.");

    private static RecordingHandler TokenThenProcessHandler(
        List<CapturedRequest> requests,
        Func<CapturedRequest, HttpResponseMessage> processResponse) =>
        new(requests, request =>
            request.Uri.AbsolutePath.EndsWith("/token", StringComparison.Ordinal)
                ? JsonResponse($$"""{"access_token":"{{AccessToken}}","expires_in":3600,"token_type":"Bearer"}""")
                : processResponse(request));

    private static string CreateMetadata(
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        bool hasValidData = true) =>
        JsonSerializer.Serialize(new
        {
            products = new[]
            {
                new
                {
                    sourceIdentifier,
                    acquiredAtUtc = acquiredAtUtc.ToString(
                        "yyyy-MM-dd'T'HH:mm:ss.FFFFFFF'Z'",
                        System.Globalization.CultureInfo.InvariantCulture)
                }
            },
            hasValidData
        });

    private static byte[] CreateHostileProcessArchive(string archiveKind)
    {
        if (string.Equals(archiveKind, "malformed-tar", StringComparison.Ordinal))
        {
            return "not a tar archive"u8.ToArray();
        }

        if (string.Equals(archiveKind, "oversized-declared-entry", StringComparison.Ordinal))
        {
            return CreateOversizedDeclaredEntryArchive();
        }

        using var archive = new MemoryStream();
        using (var writer = new TarWriter(archive, leaveOpen: true))
        {
            var metadata = Encoding.UTF8.GetBytes(CreateMetadata(SourceIdentifier, AcquiredAtUtc));
            switch (archiveKind)
            {
                case "path-entry":
                    WriteTarEntry(writer, "../default.png", CreatePng());
                    WriteTarEntry(writer, "userdata.json", metadata);
                    break;

                case "symbolic-link":
                    writer.WriteEntry(new PaxTarEntry(TarEntryType.SymbolicLink, "default.png")
                    {
                        LinkName = "userdata.json"
                    });
                    WriteTarEntry(writer, "userdata.json", metadata);
                    break;

                case "duplicate-metadata":
                    WriteTarEntry(writer, "default.png", CreatePng());
                    WriteTarEntry(writer, "userdata.json", metadata);
                    WriteTarEntry(writer, "userdata.json", metadata);
                    break;

                case "oversized-metadata":
                    WriteTarEntry(writer, "default.png", CreatePng());
                    WriteTarEntry(writer, "userdata.json", new byte[(16 * 1024) + 1]);
                    break;

                default:
                    throw new ArgumentOutOfRangeException(nameof(archiveKind));
            }
        }

        return archive.ToArray();
    }

    private static byte[] CreateOversizedDeclaredEntryArchive()
    {
        using var archive = new MemoryStream();
        using (var writer = new TarWriter(archive, leaveOpen: true))
        {
            writer.WriteEntry(new UstarTarEntry(TarEntryType.RegularFile, "default.png")
            {
                DataStream = new MemoryStream([0], writable: false)
            });
        }

        var content = archive.ToArray();
        var sizeText = Convert.ToString((2 * 1024 * 1024) + 1, 8).PadLeft(11, '0') + '\0';
        Encoding.ASCII.GetBytes(sizeText).CopyTo(content, 124);
        content.AsSpan(148, 8).Fill((byte)' ');
        var checksum = content.AsSpan(0, 512).ToArray().Sum(value => (int)value);
        var checksumText = Convert.ToString(checksum, 8).PadLeft(6, '0') + "\0 ";
        Encoding.ASCII.GetBytes(checksumText).CopyTo(content, 148);
        return content;
    }

    private static byte[] CreateProcessArchive(
        string metadata,
        bool includePreview = true,
        bool includeMetadata = true,
        bool includeExtra = false,
        bool duplicatePreview = false)
    {
        using var archive = new MemoryStream();
        using (var writer = new TarWriter(archive, leaveOpen: true))
        {
            if (includePreview)
            {
                WriteTarEntry(writer, "default.png", CreatePng());
            }

            if (duplicatePreview)
            {
                WriteTarEntry(writer, "default.png", CreatePng());
            }

            if (includeMetadata)
            {
                WriteTarEntry(writer, "userdata.json", Encoding.UTF8.GetBytes(metadata));
            }

            if (includeExtra)
            {
                WriteTarEntry(writer, "unexpected.txt", "raw"u8.ToArray());
            }
        }

        return archive.ToArray();
    }

    private static void WriteTarEntry(TarWriter writer, string name, byte[] content)
    {
        var entry = new PaxTarEntry(TarEntryType.RegularFile, name)
        {
            DataStream = new MemoryStream(content, writable: false)
        };
        writer.WriteEntry(entry);
    }

    private static byte[] CreatePng()
    {
        const string base64 =
            "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M/wHwAF/gL+X7OaAAAAAElFTkSuQmCC";
        return Convert.FromBase64String(base64);
    }

    private static HttpResponseMessage TarResponse(byte[] content)
    {
        var response = new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new ByteArrayContent(content)
        };
        response.Content.Headers.ContentType = new MediaTypeHeaderValue("application/x-tar");
        return response;
    }

    private static HttpResponseMessage JsonResponse(string body) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json")
        };

    private static void AssertProcessRequest(string requestBody)
    {
        using var document = JsonDocument.Parse(requestBody);
        var root = document.RootElement;
        var bounds = root.GetProperty("input").GetProperty("bounds");
        Assert.Equal(
            [10d, 56d, 10.01d, 56.01d],
            bounds.GetProperty("bbox").EnumerateArray().Select(value => value.GetDouble()).ToArray());
        Assert.Equal(
            "http://www.opengis.net/def/crs/OGC/1.3/CRS84",
            bounds.GetProperty("properties").GetProperty("crs").GetString());
        Assert.Equal("Polygon", bounds.GetProperty("geometry").GetProperty("type").GetString());
        Assert.Equal(5, bounds.GetProperty("geometry").GetProperty("coordinates")[0].GetArrayLength());

        var data = root.GetProperty("input").GetProperty("data")[0];
        Assert.Equal("sentinel-1-grd", data.GetProperty("type").GetString());
        var dataFilter = data.GetProperty("dataFilter");
        Assert.Equal("2024-09-17T00:00:00Z", dataFilter.GetProperty("timeRange").GetProperty("from").GetString());
        Assert.Equal(
            "2024-09-17T23:59:59.9999999Z",
            dataFilter.GetProperty("timeRange").GetProperty("to").GetString());
        Assert.Equal("mostRecent", dataFilter.GetProperty("mosaickingOrder").GetString());
        Assert.Equal("HIGH", dataFilter.GetProperty("resolution").GetString());
        Assert.Equal("IW", dataFilter.GetProperty("acquisitionMode").GetString());
        Assert.Equal("DV", dataFilter.GetProperty("polarization").GetString());

        var processing = data.GetProperty("processing");
        Assert.Equal("GAMMA0_ELLIPSOID", processing.GetProperty("backCoeff").GetString());
        Assert.True(processing.GetProperty("orthorectify").GetBoolean());
        Assert.Equal("COPERNICUS_30", processing.GetProperty("demInstance").GetString());

        var output = root.GetProperty("output");
        Assert.Equal(256, output.GetProperty("width").GetInt32());
        Assert.Equal(256, output.GetProperty("height").GetInt32());
        var responses = output.GetProperty("responses");
        Assert.Equal(2, responses.GetArrayLength());
        Assert.Equal("default", responses[0].GetProperty("identifier").GetString());
        Assert.Equal("image/png", responses[0].GetProperty("format").GetProperty("type").GetString());
        Assert.Equal("userdata", responses[1].GetProperty("identifier").GetString());
        Assert.Equal("application/json", responses[1].GetProperty("format").GetProperty("type").GetString());

        var evalscript = root.GetProperty("evalscript").GetString();
        Assert.Contains("//VERSION=3", evalscript, StringComparison.Ordinal);
        Assert.Contains("dataMask", evalscript, StringComparison.Ordinal);
        Assert.Contains("Mosaicking.ORBIT", evalscript, StringComparison.Ordinal);
        Assert.Contains("sentinel1ProductId", evalscript, StringComparison.Ordinal);
        Assert.Contains("outputMetadata.userData", evalscript, StringComparison.Ordinal);
        Assert.Contains("hasValidData", evalscript, StringComparison.Ordinal);
        Assert.DoesNotContain(SourceIdentifier, evalscript, StringComparison.Ordinal);
        Assert.DoesNotContain(ClientId, evalscript, StringComparison.Ordinal);
        Assert.DoesNotContain(ClientSecret, evalscript, StringComparison.Ordinal);
        Assert.DoesNotContain(AccessToken, evalscript, StringComparison.Ordinal);
    }

    private sealed record CapturedRequest(
        HttpMethod Method,
        Uri Uri,
        string? Body,
        string? AuthorizationScheme,
        string? AuthorizationParameter,
        string? Accept,
        string? ContentType);

    private sealed class RecordingHandler : HttpMessageHandler
    {
        private readonly List<CapturedRequest> _requests;
        private readonly Func<CapturedRequest, CancellationToken, Task<HttpResponseMessage>> _responder;

        public RecordingHandler(
            List<CapturedRequest> requests,
            Func<CapturedRequest, HttpResponseMessage> responder)
            : this(requests, (request, _) => Task.FromResult(responder(request)))
        {
        }

        public RecordingHandler(
            List<CapturedRequest> requests,
            Func<CapturedRequest, CancellationToken, Task<HttpResponseMessage>> responder)
        {
            _requests = requests;
            _responder = responder;
        }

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
                request.Headers.Accept.SingleOrDefault()?.MediaType,
                request.Content?.Headers.ContentType?.MediaType);
            _requests.Add(captured);
            return await _responder(captured, cancellationToken);
        }
    }

    private sealed class RecordingPreviewStore : IProviderPreviewStore
    {
        public int StoreCalls { get; private set; }

        public byte[]? StoredContent { get; private set; }

        public ProviderPreviewStorageRequest? StorageRequest { get; private set; }

        public bool RejectWrite { get; init; }

        public Exception? WriteException { get; init; }

        public StoredProviderPreview? ReturnedPreview { get; init; }

        public StoredProviderPreview StoredPreview { get; } = new(
            $"preview://v1/{new string('a', 64)}.png",
            "image/png",
            68,
            256,
            256);

        public async Task<StoredProviderPreview?> StoreAsync(
            Stream content,
            ProviderPreviewStorageRequest request,
            CancellationToken cancellationToken = default)
        {
            StoreCalls++;
            StorageRequest = request;
            if (WriteException is not null)
            {
                throw WriteException;
            }

            using var buffer = new MemoryStream();
            await content.CopyToAsync(buffer, cancellationToken);
            StoredContent = buffer.ToArray();
            return RejectWrite
                ? null
                : ReturnedPreview ?? StoredPreview with { ByteCount = StoredContent.LongLength };
        }

        public Task<ProviderPreviewContent?> ReadAsync(
            string? previewReference,
            long maximumBytes,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<ProviderPreviewContent?>(null);

        public Task<bool> DeleteAsync(
            string? previewReference,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(false);

        public Task<PreviewTemporaryFileCleanupResult> CleanupTemporaryFilesAsync(
            DateTimeOffset staleBeforeUtc,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(new PreviewTemporaryFileCleanupResult(0, 0, 0));
    }
}
