using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class GuardedLiveDataProviderTests
{
    [Theory]
    [InlineData("fixture", false, false, LiveProviderAvailability.Disabled)]
    [InlineData("live", false, true, LiveProviderAvailability.Disabled)]
    [InlineData("live", true, false, LiveProviderAvailability.NotConfigured)]
    [InlineData("live", true, true, LiveProviderAvailability.Enabled)]
    [InlineData("unsupported", true, true, LiveProviderAvailability.Disabled)]
    public void CreatePolicy_EvaluatesOnlyTheExplicitEnabledLiveConfiguration(
        string sourceMode,
        bool liveEnabled,
        bool credentialsAvailable,
        LiveProviderAvailability expectedAvailability)
    {
        var policy = LiveProviderPolicy.Create(sourceMode, liveEnabled, credentialsAvailable);

        Assert.Equal(expectedAvailability, policy.Availability);
        Assert.Equal(expectedAvailability == LiveProviderAvailability.Enabled, policy.CanContactProvider);
    }

    [Theory]
    [InlineData("fixture", false, false)]
    [InlineData("live", false, true)]
    [InlineData("fixture", true, true)]
    [InlineData("unsupported", true, true)]
    public async Task FindOffersAsync_WhenLivePolicyCannotContact_DoesNotConstructOrContactTheProvider(
        string sourceMode,
        bool liveEnabled,
        bool credentialsAvailable)
    {
        var providerFactoryCalls = 0;
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create(sourceMode, liveEnabled, credentialsAvailable),
            () =>
            {
                providerFactoryCalls++;
                return new RecordingDataProvider();
            });

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var failure = Assert.IsType<ProviderOfferSearchFailure>(outcome);
        Assert.Equal(DiagnosticKind.AuthenticationOrConfiguration, failure.Kind);
        Assert.Equal(0, providerFactoryCalls);
    }

    [Fact]
    public async Task FindOffersAsync_WhenCredentialsAreIncomplete_DoesNotConstructOrContactTheProvider()
    {
        var providerFactoryCalls = 0;
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: false),
            () =>
            {
                providerFactoryCalls++;
                return new RecordingDataProvider();
            });

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var failure = Assert.IsType<ProviderOfferSearchFailure>(outcome);
        Assert.Equal(DiagnosticKind.AuthenticationOrConfiguration, failure.Kind);
        Assert.Equal(0, providerFactoryCalls);
    }

    [Fact]
    public async Task FindOffersAsync_WhenLiveModeIsEnabled_ForwardsTheExactBoundedSentinelOneRequest()
    {
        var request = CreateSearchRequest();
        var recordingProvider = new RecordingDataProvider();
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => recordingProvider);

        var outcome = await provider.FindOffersAsync(request);

        Assert.Same(recordingProvider.SearchOutcome, outcome);
        Assert.Same(request, recordingProvider.SearchRequest);
        Assert.Equal("sentinel-1", recordingProvider.SearchRequest!.Collection);
        Assert.Equal(new DateOnly(2024, 9, 9), recordingProvider.SearchRequest.DateRange.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), recordingProvider.SearchRequest.DateRange.End);
        Assert.Equal(5, recordingProvider.SearchRequest.Bounds.MaximumOffersPerSelection);
        Assert.Equal(TimeSpan.FromSeconds(20), recordingProvider.SearchRequest.Bounds.OfferSearchTimeout);
        Assert.Equal(TimeSpan.FromSeconds(90), recordingProvider.SearchRequest.Bounds.AcquisitionTimeout);
        Assert.Equal(1024, recordingProvider.SearchRequest.Bounds.MaximumPreviewWidthPixels);
        Assert.Equal(1024, recordingProvider.SearchRequest.Bounds.MaximumPreviewHeightPixels);
        Assert.Equal(2 * 1024 * 1024, recordingProvider.SearchRequest.Bounds.MaximumPreviewBytes);
        Assert.Equal(
            [new Wgs84Position(10, 56), new Wgs84Position(10.01, 56), new Wgs84Position(10.01, 56.01), new Wgs84Position(10, 56)],
            recordingProvider.SearchRequest.AreaOfInterest.Positions);
    }

    [Fact]
    public async Task FindOffersAsync_WhenAnEnabledProviderFactoryReturnsNull_FailsAtThePermittedConstructionBoundary()
    {
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => null!);

        await Assert.ThrowsAsync<InvalidOperationException>(() => provider.FindOffersAsync(CreateSearchRequest()));
    }

    [Fact]
    public async Task FindOffersAsync_WhenEnabled_ForwardsAProviderNeutralOfferOutcome()
    {
        var expectedOutcome = new ProviderOffersFound([CreateProviderOffer()]);
        var recordingProvider = new RecordingDataProvider(searchOutcome: expectedOutcome);
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => recordingProvider);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        var found = Assert.IsType<ProviderOffersFound>(outcome);
        var offer = Assert.Single(found.Offers);
        Assert.Equal("s1-offer-001", offer.OfferId);
        Assert.Equal("sentinel-1", offer.Collection);
        Assert.Equal("S1A_IW_GRDH_1SDV_20240917T054321", offer.SourceIdentifier);
        Assert.Equal(new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero), offer.AcquiredAtUtc);
        Assert.Equal(new OfferSpatialContext(10, 56, 10.01, 56.01), offer.SpatialContext);
    }

    [Fact]
    public async Task AcquireAsync_WhenLiveModeIsDisabled_DoesNotConstructOrContactTheProvider()
    {
        var providerFactoryCalls = 0;
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: false, credentialsAvailable: true),
            () =>
            {
                providerFactoryCalls++;
                return new RecordingDataProvider();
            });

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        var failure = Assert.IsType<ProviderAcquisitionFailure>(outcome);
        Assert.Equal(DiagnosticKind.AuthenticationOrConfiguration, failure.Kind);
        Assert.Equal(0, providerFactoryCalls);
    }

    [Fact]
    public async Task AcquireAsync_WhenLiveModeIsEnabled_ForwardsTheImmutableOfferAndBounds()
    {
        var request = CreateAcquisitionRequest();
        var recordingProvider = new RecordingDataProvider();
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => recordingProvider);

        var outcome = await provider.AcquireAsync(request);

        Assert.Same(recordingProvider.AcquisitionOutcome, outcome);
        Assert.Same(request, recordingProvider.AcquisitionRequest);
        Assert.Equal("S1A_IW_GRDH_1SDV_20240917T054321", recordingProvider.AcquisitionRequest!.Offer.SourceIdentifier);
        Assert.Equal("sentinel-1", recordingProvider.AcquisitionRequest.Offer.Collection);
        Assert.Equal(TimeSpan.FromSeconds(90), recordingProvider.AcquisitionRequest.Bounds.AcquisitionTimeout);
        Assert.Equal(new DateOnly(2024, 9, 9), recordingProvider.AcquisitionRequest.DateRange.Start);
        Assert.Equal(new DateOnly(2024, 10, 9), recordingProvider.AcquisitionRequest.DateRange.End);
        Assert.Equal(
            [new Wgs84Position(10, 56), new Wgs84Position(10.01, 56), new Wgs84Position(10.01, 56.01), new Wgs84Position(10, 56)],
            recordingProvider.AcquisitionRequest.AreaOfInterest.Positions);
    }

    [Fact]
    public async Task AcquireAsync_WhenEnabled_ForwardsTheTypedPreviewSuccessOutcome()
    {
        var expectedOutcome = new ProviderAcquisitionSucceeded(
            "result-001",
            "S1A_IW_GRDH_1SDV_20240917T054321",
            new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            "opaque-preview-001",
            "image/png",
            1536,
            "clipped_rendered_preview");
        var recordingProvider = new RecordingDataProvider(acquisitionOutcome: expectedOutcome);
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => recordingProvider);

        var outcome = await provider.AcquireAsync(CreateAcquisitionRequest());

        var succeeded = Assert.IsType<ProviderAcquisitionSucceeded>(outcome);
        Assert.Equal("result-001", succeeded.ResultId);
        Assert.Equal("S1A_IW_GRDH_1SDV_20240917T054321", succeeded.SourceIdentifier);
        Assert.Equal(new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero), succeeded.AcquiredAtUtc);
        Assert.Equal("opaque-preview-001", succeeded.PreviewReference);
        Assert.Equal("image/png", succeeded.ContentType);
        Assert.Equal(1536, succeeded.PreviewByteCount);
        Assert.Equal("clipped_rendered_preview", succeeded.ProcessingSummary);
    }

    [Theory]
    [InlineData(DiagnosticKind.ProviderUnavailable)]
    [InlineData(DiagnosticKind.RequestRejected)]
    [InlineData(DiagnosticKind.RequestTimedOut)]
    [InlineData(DiagnosticKind.AuthenticationOrConfiguration)]
    [InlineData(DiagnosticKind.RateLimited)]
    [InlineData(DiagnosticKind.MalformedResponse)]
    public async Task FindOffersAsync_WhenEnabled_ForwardsOnlyTheClosedProviderFailureKind(
        DiagnosticKind expectedKind)
    {
        var expectedOutcome = new ProviderOfferSearchFailure(expectedKind);
        var recordingProvider = new RecordingDataProvider(searchOutcome: expectedOutcome);
        var provider = new GuardedLiveDataProvider(
            LiveProviderPolicy.Create("live", liveEnabled: true, credentialsAvailable: true),
            () => recordingProvider);

        var outcome = await provider.FindOffersAsync(CreateSearchRequest());

        Assert.Same(expectedOutcome, outcome);
        Assert.Equal(expectedKind, Assert.IsType<ProviderOfferSearchFailure>(outcome).Kind);
    }

    [Fact]
    public void CreateSearchRequest_WhenCollectionIsNotSentinelOne_RejectsTheDeferredLiveScope()
    {
        var dates = CreateDateRange();

        Assert.Throws<ArgumentException>(() => new ProviderOfferSearchRequest(
            CreateAreaOfInterest(),
            dates,
            "sentinel-2",
            CreateBounds()));
    }

    [Theory]
    [InlineData(0, 20, 90, 1024, 1024, 2097152)]
    [InlineData(5, 0, 90, 1024, 1024, 2097152)]
    [InlineData(5, 20, 0, 1024, 1024, 2097152)]
    [InlineData(5, 20, 90, 0, 1024, 2097152)]
    [InlineData(5, 20, 90, 1024, 0, 2097152)]
    [InlineData(5, 20, 90, 1024, 1024, 0)]
    public void CreateBounds_WhenAnyLimitIsNotPositive_RejectsTheUnsafeConfiguration(
        int maximumOffers,
        int offerSearchTimeoutSeconds,
        int acquisitionTimeoutSeconds,
        int maximumPreviewWidthPixels,
        int maximumPreviewHeightPixels,
        int maximumPreviewBytes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProviderRequestBounds(
            maximumOffers,
            TimeSpan.FromSeconds(offerSearchTimeoutSeconds),
            TimeSpan.FromSeconds(acquisitionTimeoutSeconds),
            maximumPreviewWidthPixels,
            maximumPreviewHeightPixels,
            maximumPreviewBytes));
    }

    [Theory]
    [InlineData(6, 20, 90, 1024, 1024, 2097152)]
    [InlineData(5, 21, 90, 1024, 1024, 2097152)]
    [InlineData(5, 20, 91, 1024, 1024, 2097152)]
    [InlineData(5, 20, 90, 1025, 1024, 2097152)]
    [InlineData(5, 20, 90, 1024, 1025, 2097152)]
    [InlineData(5, 20, 90, 1024, 1024, 2097153)]
    public void CreateBounds_WhenAnyLimitExceedsTheApprovedCap_RejectsTheUnsafeConfiguration(
        int maximumOffers,
        int offerSearchTimeoutSeconds,
        int acquisitionTimeoutSeconds,
        int maximumPreviewWidthPixels,
        int maximumPreviewHeightPixels,
        int maximumPreviewBytes)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ProviderRequestBounds(
            maximumOffers,
            TimeSpan.FromSeconds(offerSearchTimeoutSeconds),
            TimeSpan.FromSeconds(acquisitionTimeoutSeconds),
            maximumPreviewWidthPixels,
            maximumPreviewHeightPixels,
            maximumPreviewBytes));
    }

    [Fact]
    public void CreateProviderOffer_WhenAcquisitionTimestampIsNotUtc_RejectsTheUnsafeBoundary()
    {
        Assert.Throws<ArgumentException>(() => new ProviderOffer(
            "s1-offer-001",
            "sentinel-1",
            "S1A_IW_GRDH_1SDV_20240917T054321",
            new DateTimeOffset(2024, 9, 17, 7, 43, 21, TimeSpan.FromHours(2)),
            new OfferSpatialContext(10, 56, 10.01, 56.01)));
    }

    private static ProviderOfferSearchRequest CreateSearchRequest() => new(
        CreateAreaOfInterest(),
        CreateDateRange(),
        "sentinel-1",
        CreateBounds());

    private static ProviderAcquisitionRequest CreateAcquisitionRequest() => new(
        CreateProviderOffer(),
        CreateAreaOfInterest(),
        CreateDateRange(),
        CreateBounds());

    private static ProviderOffer CreateProviderOffer() => new(
        "s1-offer-001",
        "sentinel-1",
        "S1A_IW_GRDH_1SDV_20240917T054321",
        new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        new OfferSpatialContext(10, 56, 10.01, 56.01));

    private static Wgs84PolygonInput CreateAreaOfInterest() => Assert.IsType<Wgs84PolygonInput>(
        Wgs84PolygonInput.TryCreate(
            [
                new Wgs84Position(10, 56),
                new Wgs84Position(10.01, 56),
                new Wgs84Position(10.01, 56.01),
                new Wgs84Position(10, 56)
            ]).Value);

    private static DateRange CreateDateRange() => Assert.IsType<DateRange>(
        DateRange.TryCreate(
            new DateOnly(2024, 9, 9),
            new DateOnly(2024, 10, 9),
            new DateRangeLimit(31)).Value);

    private static ProviderRequestBounds CreateBounds() => new(
        maximumOffersPerSelection: 5,
        offerSearchTimeout: TimeSpan.FromSeconds(20),
        acquisitionTimeout: TimeSpan.FromSeconds(90),
        maximumPreviewWidthPixels: 1024,
        maximumPreviewHeightPixels: 1024,
        maximumPreviewBytes: 2 * 1024 * 1024);

    private sealed class RecordingDataProvider(
        ProviderOfferSearchOutcome? searchOutcome = null,
        ProviderAcquisitionOutcome? acquisitionOutcome = null) : IInvestigationDataProvider
    {
        public ProviderOfferSearchOutcome SearchOutcome { get; } = searchOutcome ?? new ProviderNoOffers();

        public ProviderAcquisitionOutcome AcquisitionOutcome { get; } = acquisitionOutcome ?? new ProviderAcquisitionNoData();

        public ProviderOfferSearchRequest? SearchRequest { get; private set; }

        public ProviderAcquisitionRequest? AcquisitionRequest { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default)
        {
            SearchRequest = request;
            return Task.FromResult(SearchOutcome);
        }

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            AcquisitionRequest = request;
            return Task.FromResult(AcquisitionOutcome);
        }
    }
}
