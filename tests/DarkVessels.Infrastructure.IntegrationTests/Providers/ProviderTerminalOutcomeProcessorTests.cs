using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Providers;
using Microsoft.Extensions.Logging.Abstractions;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class ProviderTerminalOutcomeProcessorTests
{
    [Fact]
    public async Task ProcessAsync_WhenProviderReturnsNoData_MarksTheActiveInvestigationNoData()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var investigation = CreateAcquiringInvestigation(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, terminalAtUtc);

        var applied = await processor.ProcessAsync(investigation, CreateAcquisitionRequest());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, investigation.State);
        Assert.Equal(terminalAtUtc, investigation.TerminalAtUtc);
        Assert.Equal("no_matching_renderable_result", investigation.SafeMessageCode);
        Assert.Null(investigation.FailureCategory);
        Assert.Null(investigation.Result);
    }

    [Theory]
    [InlineData(DiagnosticKind.ProviderUnavailable, "provider_unavailable", "source_temporarily_unavailable")]
    [InlineData(DiagnosticKind.RequestRejected, "request_rejected", "source_rejected_request")]
    [InlineData(DiagnosticKind.RequestTimedOut, "timeout", "source_request_timed_out")]
    [InlineData(DiagnosticKind.AuthenticationOrConfiguration, "authentication_or_configuration", "live_source_not_configured")]
    [InlineData(DiagnosticKind.RateLimited, "rate_limited", "source_rate_limited")]
    [InlineData(DiagnosticKind.MalformedResponse, "malformed_response", "source_response_invalid")]
    public async Task ProcessAsync_WhenProviderReturnsAClosedFailure_RecordsOnlyTheAllowListedTerminalFields(
        DiagnosticKind kind,
        string expectedCategory,
        string expectedSafeMessageCode)
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var investigation = CreateAcquiringInvestigation(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionFailure(kind));
        var processor = CreateProcessor(provider, terminalAtUtc);

        var applied = await processor.ProcessAsync(investigation, CreateAcquisitionRequest());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, investigation.State);
        Assert.Equal(terminalAtUtc, investigation.TerminalAtUtc);
        Assert.Equal(expectedCategory, investigation.FailureCategory);
        Assert.Equal(expectedSafeMessageCode, investigation.SafeMessageCode);
        Assert.Null(investigation.Result);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationIsAlreadyTerminal_DoesNotContactTheProviderOrApplyAnotherEffect()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var investigation = CreateAcquiringInvestigation(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, terminalAtUtc);

        var firstApplied = await processor.ProcessAsync(investigation, CreateAcquisitionRequest());
        var repeatedApplied = await processor.ProcessAsync(investigation, CreateAcquisitionRequest());

        Assert.True(firstApplied);
        Assert.False(repeatedApplied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, investigation.State);
        Assert.Equal(terminalAtUtc, investigation.TerminalAtUtc);
        Assert.Equal("no_matching_renderable_result", investigation.SafeMessageCode);
        Assert.Null(investigation.FailureCategory);
    }

    [Fact]
    public async Task ProcessAsync_WhenProviderReturnsSuccess_RefusesToPersistAnUnmodelledLivePreview()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var investigation = CreateAcquiringInvestigation(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionSucceeded(
            "provider-result-001",
            "S1A_IW_GRDH_1SDV_20240917T054321",
            new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            "provider-preview-001",
            "image/png",
            1024,
            "clipped_rendered_preview"));
        var processor = CreateProcessor(provider, terminalAtUtc);

        await Assert.ThrowsAsync<NotSupportedException>(() => processor.ProcessAsync(investigation, CreateAcquisitionRequest()));

        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Null(investigation.TerminalAtUtc);
        Assert.Null(investigation.Result);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationIsNotActive_DoesNotContactTheProvider()
    {
        var investigation = Investigation.CreateQueued(
            Guid.Parse("55a114fe-cc48-4904-9c81-b7433e399563"),
            "live");
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(
            provider,
            new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<InvalidOperationException>(() => processor.ProcessAsync(investigation, CreateAcquisitionRequest()));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Queued, investigation.State);
        Assert.Null(investigation.TerminalAtUtc);
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("diagnosticRecorder")]
    [InlineData("timeProvider")]
    public void CreateProcessor_WhenARequiredDependencyIsNull_RejectsItAtTheBoundary(string dependency)
    {
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var diagnosticRecorder = new SafeOperationalDiagnosticRecorder(
            FixtureSafeMessageCatalog.LoadEmbedded(),
            NullLogger<SafeOperationalDiagnosticRecorder>.Instance);
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero));

        var exception = dependency switch
        {
            "provider" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(null!, diagnosticRecorder, timeProvider)),
            "diagnosticRecorder" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(provider, null!, timeProvider)),
            "timeProvider" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(provider, diagnosticRecorder, null!)),
            _ => throw new InvalidOperationException("Unexpected dependency test case.")
        };

        Assert.Equal(dependency, exception.ParamName);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationUsesFixtureMode_DoesNotContactTheProvider()
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var investigation = Investigation.CreateQueued(
            Guid.Parse("8738f85e-c197-4935-b1ae-93b62dd5b56b"),
            "fixture");
        investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, acquiringAtUtc.AddSeconds(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() => processor.ProcessAsync(investigation, CreateAcquisitionRequest()));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Acquiring, investigation.State);
        Assert.Null(investigation.TerminalAtUtc);
    }

    private static ProviderTerminalOutcomeProcessor CreateProcessor(
        IInvestigationDataProvider provider,
        DateTimeOffset terminalAtUtc) => new(
            provider,
            new SafeOperationalDiagnosticRecorder(
                FixtureSafeMessageCatalog.LoadEmbedded(),
                NullLogger<SafeOperationalDiagnosticRecorder>.Instance),
            new FixedTimeProvider(terminalAtUtc));

    private static Investigation CreateAcquiringInvestigation(DateTimeOffset acquiringAtUtc)
    {
        var investigation = Investigation.CreateQueued(
            Guid.Parse("d2e4530a-4b75-442b-bfea-2b3b551e663d"),
            "live");
        investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        return investigation;
    }

    private static ProviderAcquisitionRequest CreateAcquisitionRequest() => new(
        new ProviderOffer(
            "s1-offer-001",
            "sentinel-1",
            "S1A_IW_GRDH_1SDV_20240917T054321",
            new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            new OfferSpatialContext(10, 56, 10.01, 56.01)),
        Assert.IsType<Wgs84PolygonInput>(
            Wgs84PolygonInput.TryCreate(
                [
                    new Wgs84Position(10, 56),
                    new Wgs84Position(10.01, 56),
                    new Wgs84Position(10.01, 56.01),
                    new Wgs84Position(10, 56)
                ]).Value),
        Assert.IsType<DateRange>(
            DateRange.TryCreate(
                new DateOnly(2024, 9, 9),
                new DateOnly(2024, 10, 9),
                new DateRangeLimit(31)).Value),
        new ProviderRequestBounds(
            maximumOffersPerSelection: 5,
            offerSearchTimeout: TimeSpan.FromSeconds(20),
            acquisitionTimeout: TimeSpan.FromSeconds(90),
            maximumPreviewWidthPixels: 1024,
            maximumPreviewHeightPixels: 1024,
            maximumPreviewBytes: 2 * 1024 * 1024));

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingDataProvider(ProviderAcquisitionOutcome acquisitionOutcome) : IInvestigationDataProvider
    {
        public int AcquisitionCalls { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            AcquisitionCalls++;
            return Task.FromResult(acquisitionOutcome);
        }
    }
}
