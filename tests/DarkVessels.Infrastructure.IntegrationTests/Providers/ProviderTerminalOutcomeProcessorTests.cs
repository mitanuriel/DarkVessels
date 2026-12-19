using System.Text.Json;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

public sealed class ProviderTerminalOutcomeProcessorTests
{
    private static readonly Guid SelectionId = Guid.Parse("28c62cc9-fe0a-459a-a7ee-11aac3be7ecb");

    [Theory]
    [InlineData(true, 1)]
    [InlineData(false, 0)]
    public async Task OpticalOrder_DisabledOrTimedOut_DoesNotRetryOrSubstituteRadar(bool enabled, int calls)
    {
        var now = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var order = CreateOrder(now, optical: true);
        var selection = CreateSelection();
        selection.RequestedCollections = ["sentinel-2"];
        var provider = new RecordingDataProvider(new ProviderAcquisitionFailure(DiagnosticKind.RequestTimedOut));
        var processor = CreateProcessor(provider, now.AddSeconds(1),
            retryPolicy: new ProviderRetryPolicy(2, TimeSpan.FromSeconds(30)),
            collections: new LiveCollections(enabled));

        Assert.True(await processor.ProcessAsync(order, selection));
        Assert.False(await processor.ProcessAsync(order, selection));
        Assert.Equal(calls, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, order.Investigation.State);
        Assert.Equal(0, order.Investigation.RetryCount);
        Assert.Null(order.Investigation.Result);
    }

    [Fact]
    public async Task ProcessAsync_WhenProviderReturnsNoData_MarksTheActiveInvestigationNoData()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var order = CreateOrder(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, terminalAtUtc);

        var applied = await processor.ProcessAsync(order, CreateSelection());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, order.Investigation.State);
        Assert.Equal(terminalAtUtc, order.Investigation.TerminalAtUtc);
        Assert.Equal("no_matching_renderable_result", order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.FailureCategory);
        Assert.Null(order.Investigation.Result);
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
        var order = CreateOrder(terminalAtUtc.AddSeconds(-1));
        var provider = new RecordingDataProvider(new ProviderAcquisitionFailure(kind));
        var processor = CreateProcessor(provider, terminalAtUtc);

        var applied = await processor.ProcessAsync(order, CreateSelection());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, order.Investigation.State);
        Assert.Equal(terminalAtUtc, order.Investigation.TerminalAtUtc);
        Assert.Equal(expectedCategory, order.Investigation.FailureCategory);
        Assert.Equal(expectedSafeMessageCode, order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.Result);
    }

    [Fact]
    public async Task ProcessAsync_WhenConfiguredTransientFailureHasRetriesRemaining_SchedulesOneSafeRetry()
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var order = CreateOrder(acquiringAtUtc);
        var provider = new RecordingDataProvider(
            new ProviderAcquisitionFailure(DiagnosticKind.RequestTimedOut));
        var processor = CreateProcessor(
            provider,
            acquiringAtUtc.AddSeconds(1),
            retryPolicy: new ProviderRetryPolicy(
                maximumRetries: 2,
                initialDelay: TimeSpan.FromSeconds(30)));

        var applied = await processor.ProcessAsync(order, CreateSelection());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
        Assert.Equal(1, order.Investigation.RetryCount);
        Assert.Equal(acquiringAtUtc.AddSeconds(31), order.Investigation.NextAttemptAtUtc);
        Assert.Equal("timeout", order.Investigation.FailureCategory);
        Assert.Equal("source_request_timed_out", order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.TerminalAtUtc);
        Assert.Null(order.Investigation.PerformanceEvidence);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationIsAlreadyTerminal_DoesNotContactTheProviderOrApplyAnotherEffect()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var order = CreateOrder(terminalAtUtc.AddSeconds(-1));
        var selection = CreateSelection();
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, terminalAtUtc);

        var firstApplied = await processor.ProcessAsync(order, selection);
        var repeatedApplied = await processor.ProcessAsync(order, selection);

        Assert.True(firstApplied);
        Assert.False(repeatedApplied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, order.Investigation.State);
        Assert.Equal(terminalAtUtc, order.Investigation.TerminalAtUtc);
        Assert.Equal("no_matching_renderable_result", order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.FailureCategory);
    }

    [Fact]
    public async Task ProcessAsync_WhenProviderReturnsValidatedSuccess_PersistsSelectedOfferProvenanceAndIgnoresReplay()
    {
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var order = CreateOrder(terminalAtUtc.AddSeconds(-1));
        var selection = CreateSelection();
        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var bounds = CreateBounds();
        var processor = CreateProcessor(provider, terminalAtUtc, bounds);

        var applied = await processor.ProcessAsync(order, selection);
        var replayApplied = await processor.ProcessAsync(order, selection);

        Assert.True(applied);
        Assert.False(replayApplied);
        Assert.Equal(1, provider.AcquisitionCalls);
        var request = Assert.IsType<ProviderAcquisitionRequest>(provider.AcquisitionRequest);
        Assert.Same(bounds, request.Bounds);
        Assert.Equal(selection.StartDate, request.DateRange.Start);
        Assert.Equal(selection.EndDate, request.DateRange.End);
        Assert.Equal(
            selection.AreaOfInterest.ExteriorRing.Coordinates.Select(coordinate => (coordinate.X, coordinate.Y)),
            request.AreaOfInterest.Positions.Select(position => (position.Longitude, position.Latitude)));
        Assert.Equal(order.SelectedOffer.OfferId, request.Offer.OfferId);
        Assert.Equal(InvestigationState.Succeeded, order.Investigation.State);
        Assert.Equal(terminalAtUtc, order.Investigation.TerminalAtUtc);
        Assert.Null(order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.FailureCategory);
        var result = Assert.IsType<InvestigationResult>(order.Investigation.Result);
        Assert.Equal($"cdse-preview-{new string('a', 64)}", result.ResultId);
        Assert.Equal("live", result.SourceMode);
        Assert.Equal(order.SelectedOffer.SourceIdentifier, result.SourceIdentifier);
        Assert.Equal(order.SelectedOffer.AcquiredAtUtc, result.AcquiredAtUtc);
        Assert.Equal($"preview://v1/{new string('b', 64)}.png", result.PreviewReference);
        Assert.Equal(
            "Rendered Sentinel-1 GRD preview. No vessel-detection analysis was performed.",
            result.ProcessingSummary);
        Assert.Null(result.MarkerSetId);
        var evidence = Assert.IsType<InvestigationPerformanceEvidence>(order.Investigation.PerformanceEvidence);
        Assert.Null(evidence.CatalogueQueryDuration);
        Assert.Null(evidence.ProcessingDuration);
        Assert.Null(evidence.ProductCount);
        Assert.NotNull(evidence.AcquisitionDuration);
        Assert.Equal(TimeSpan.FromSeconds(1), evidence.TotalJobDuration);
        Assert.Equal(TimeSpan.FromSeconds(1), evidence.QueueAge);
        Assert.Equal(0, evidence.RetryCount);
        Assert.Equal(1024, evidence.TransferredOrProducedByteCount);
        Assert.Equal(bounds.MaximumPreviewWidthPixels, evidence.MaximumPreviewWidthPixels);
        Assert.Equal(bounds.MaximumPreviewHeightPixels, evidence.MaximumPreviewHeightPixels);
        Assert.Equal(bounds.MaximumPreviewBytes, evidence.MaximumPreviewBytes);
        Assert.Equal(bounds.AcquisitionTimeout, evidence.AcquisitionTimeout);
    }

    [Theory]
    [InlineData("result_id")]
    [InlineData("source_identifier")]
    [InlineData("acquisition_time")]
    [InlineData("preview_reference")]
    [InlineData("content_type")]
    [InlineData("empty_preview")]
    [InlineData("oversized_preview")]
    [InlineData("processing_summary")]
    public async Task ProcessAsync_WhenProviderSuccessIsUnsafeOrMismatched_FailsClosedWithoutPersistingRawValues(
        string invalidField)
    {
        const string redactionSentinel = "TEST_SECRET_SENTINEL_6F2B";
        var terminalAtUtc = new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero);
        var order = CreateOrder(terminalAtUtc.AddSeconds(-1));
        var success = invalidField switch
        {
            "result_id" => CreateSucceededOutcome() with { ResultId = redactionSentinel },
            "source_identifier" => CreateSucceededOutcome() with { SourceIdentifier = redactionSentinel },
            "acquisition_time" => CreateSucceededOutcome() with
            {
                AcquiredAtUtc = new DateTimeOffset(2024, 9, 18, 5, 43, 21, TimeSpan.Zero)
            },
            "preview_reference" => CreateSucceededOutcome() with
            {
                PreviewReference = $"file:///tmp/{redactionSentinel}.png"
            },
            "content_type" => CreateSucceededOutcome() with { ContentType = "application/octet-stream" },
            "empty_preview" => CreateSucceededOutcome() with { PreviewByteCount = 0 },
            "oversized_preview" => CreateSucceededOutcome() with { PreviewByteCount = (2 * 1024 * 1024) + 1 },
            "processing_summary" => CreateSucceededOutcome() with { ProcessingSummary = redactionSentinel },
            _ => throw new InvalidOperationException("Unexpected invalid success field.")
        };
        var provider = new RecordingDataProvider(success);
        var processor = CreateProcessor(provider, terminalAtUtc);

        var applied = await processor.ProcessAsync(order, CreateSelection());

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Failed, order.Investigation.State);
        Assert.Equal(terminalAtUtc, order.Investigation.TerminalAtUtc);
        Assert.Equal("malformed_response", order.Investigation.FailureCategory);
        Assert.Equal("source_response_invalid", order.Investigation.SafeMessageCode);
        Assert.Null(order.Investigation.Result);
        Assert.DoesNotContain(
            redactionSentinel,
            JsonSerializer.Serialize(order.Investigation),
            StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProcessAsync_WhenSameOrganisationOrderAndSelectionHaveDifferentOwners_AppliesOutcome()
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var order = CreateOrder(acquiringAtUtc, ownerUserId: "analyst-a");
        var selection = CreateSelection();
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, acquiringAtUtc.AddSeconds(1));

        var applied = await processor.ProcessAsync(order, selection);

        Assert.True(applied);
        Assert.Equal(1, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.NoData, order.Investigation.State);
    }

    [Theory]
    [InlineData("selection_id")]
    [InlineData("organisation")]
    [InlineData("selection_source")]
    [InlineData("collection")]
    [InlineData("date_range")]
    [InlineData("offer_outside_date_range")]
    [InlineData("aoi_srid")]
    [InlineData("aoi_hole")]
    public async Task ProcessAsync_WhenPersistedContextDoesNotMatchOrder_RejectsBeforeProviderContact(
        string mismatchedField)
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var order = CreateOrder(acquiringAtUtc);
        var selection = CreateSelection();
        switch (mismatchedField)
        {
            case "selection_id":
                selection.Id = Guid.Parse("d2c3b166-44d6-4b27-a1b9-e34a2686041f");
                break;
            case "organisation":
                selection.OrganisationId = "org-beta";
                break;
            case "selection_source":
                selection.SourceMode = "fixture";
                break;
            case "collection":
                selection.RequestedCollections = ["sentinel-2"];
                break;
            case "date_range":
                selection.EndDate = selection.StartDate.AddDays(31);
                break;
            case "offer_outside_date_range":
                selection.StartDate = new DateOnly(2024, 9, 18);
                selection.EndDate = new DateOnly(2024, 9, 19);
                break;
            case "aoi_srid":
                selection.AreaOfInterest.SRID = 3857;
                break;
            case "aoi_hole":
                selection.AreaOfInterest = CreatePolygonWithHole();
                break;
            default:
                throw new InvalidOperationException("Unexpected persisted-context mismatch field.");
        }

        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var processor = CreateProcessor(provider, acquiringAtUtc.AddSeconds(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            processor.ProcessAsync(order, selection));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Acquiring, order.Investigation.State);
        Assert.Null(order.Investigation.TerminalAtUtc);
        Assert.Null(order.Investigation.Result);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationIsNotActive_DoesNotContactTheProvider()
    {
        var order = CreateOrder(
            new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero),
            startAcquiring: false);
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(
            provider,
            new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            processor.ProcessAsync(order, CreateSelection()));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
        Assert.Null(order.Investigation.TerminalAtUtc);
    }

    [Theory]
    [InlineData("provider")]
    [InlineData("diagnosticRecorder")]
    [InlineData("timeProvider")]
    [InlineData("bounds")]
    public void CreateProcessor_WhenARequiredDependencyIsNull_RejectsItAtTheBoundary(string dependency)
    {
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var diagnosticRecorder = new SafeOperationalDiagnosticRecorder(
            FixtureSafeMessageCatalog.LoadEmbedded(),
            NullLogger<SafeOperationalDiagnosticRecorder>.Instance);
        var timeProvider = new FixedTimeProvider(new DateTimeOffset(2026, 11, 12, 12, 30, 0, TimeSpan.Zero));
        var bounds = CreateBounds();

        var exception = dependency switch
        {
            "provider" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(null!, diagnosticRecorder, timeProvider, bounds)),
            "diagnosticRecorder" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(provider, null!, timeProvider, bounds)),
            "timeProvider" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(provider, diagnosticRecorder, null!, bounds)),
            "bounds" => Assert.Throws<ArgumentNullException>(() =>
                new ProviderTerminalOutcomeProcessor(provider, diagnosticRecorder, timeProvider, null!)),
            _ => throw new InvalidOperationException("Unexpected dependency test case.")
        };

        Assert.Equal(dependency, exception.ParamName);
    }

    [Fact]
    public async Task ProcessAsync_WhenOrderUsesFixtureMode_DoesNotContactTheProvider()
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 59, TimeSpan.Zero);
        var order = CreateFixtureOrder(acquiringAtUtc);
        var provider = new RecordingDataProvider(new ProviderAcquisitionNoData());
        var processor = CreateProcessor(provider, acquiringAtUtc.AddSeconds(1));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            processor.ProcessAsync(order, CreateSelection()));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Acquiring, order.Investigation.State);
        Assert.Null(order.Investigation.TerminalAtUtc);
    }

    [Fact]
    public async Task ProcessAsync_WhenTheInvestigationIsAlreadyProcessing_DoesNotContactTheProvider()
    {
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 12, 12, 29, 58, TimeSpan.Zero);
        var order = CreateOrder(acquiringAtUtc);
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        var provider = new RecordingDataProvider(CreateSucceededOutcome());
        var processor = CreateProcessor(provider, acquiringAtUtc.AddSeconds(2));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            processor.ProcessAsync(order, CreateSelection()));

        Assert.Equal(0, provider.AcquisitionCalls);
        Assert.Equal(InvestigationState.Processing, order.Investigation.State);
        Assert.Null(order.Investigation.TerminalAtUtc);
        Assert.Null(order.Investigation.Result);
    }

    private static ProviderTerminalOutcomeProcessor CreateProcessor(
        IInvestigationDataProvider provider,
        DateTimeOffset terminalAtUtc,
        ProviderRequestBounds? bounds = null,
        ProviderRetryPolicy? retryPolicy = null,
        LiveCollections? collections = null) => new(
            provider,
            new SafeOperationalDiagnosticRecorder(
                FixtureSafeMessageCatalog.LoadEmbedded(),
                NullLogger<SafeOperationalDiagnosticRecorder>.Instance),
            new FixedTimeProvider(terminalAtUtc),
            bounds ?? CreateBounds(),
            retryPolicy, collections);

    private static PurchaseOrder CreateOrder(
        DateTimeOffset acquiringAtUtc,
        bool startAcquiring = true,
        string ownerUserId = "buyer-a", bool optical = false)
    {
        var selectedOffer = CreateSelectedOfferSnapshot(optical);
        var order = PurchaseOrder.Create(
            id: Guid.Parse("08e2eb5e-7d60-42bb-bb5c-4d97d3c71ea3"),
            confirmation: new CheckoutConfirmation(
                Guid.Parse("75ee7e17-2828-408c-9170-8bfb1782f8bd"),
                SelectionId,
                selectedOffer.OfferId),
            ownerUserId,
            organisationId: "org-alpha",
            selectedOffer,
            investigationId: Guid.Parse("d2e4530a-4b75-442b-bfea-2b3b551e663d"),
            correlationId: Guid.Parse("16a528a6-ac7e-461a-9e4d-54ee34ec159f"),
            timeProvider: new FixedTimeProvider(acquiringAtUtc.AddSeconds(-1)));
        if (startAcquiring)
        {
            order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        }

        return order;
    }

    private static PurchaseOrder CreateFixtureOrder(DateTimeOffset acquiringAtUtc)
    {
        var selectedOffer = new SelectedOfferSnapshot(
            SourceMode: "fixture",
            OfferId: "fixture-offer",
            Collection: "sentinel-1",
            AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            SourceIdentifier: "fixture-source",
            SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
            SimulatedQuote: CreateQuote(),
            FixtureOutcomeId: "success");
        var order = PurchaseOrder.Create(
            Guid.Parse("a244c2bf-f14d-427e-bb1b-d1ad2854cd31"),
            new CheckoutConfirmation(
                Guid.Parse("ef4526bd-c8c1-4388-b938-2d971c9d407a"),
                SelectionId,
                selectedOffer.OfferId),
            "buyer-a",
            "org-alpha",
            selectedOffer,
            Guid.Parse("8738f85e-c197-4935-b1ae-93b62dd5b56b"),
            Guid.Parse("6d255a4b-2a34-42e8-a81a-56e2af88aa75"),
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(-1)));
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        return order;
    }

    private static PersistedDataSelection CreateSelection() => new()
    {
        Id = SelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "live",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = CreatePolygon()
    };

    private static Polygon CreatePolygon() =>
        new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ]);

    private static Polygon CreatePolygonWithHole()
    {
        var factory = new GeometryFactory(new PrecisionModel(), srid: 4326);
        return factory.CreatePolygon(
            factory.CreateLinearRing(CreatePolygon().ExteriorRing.Coordinates),
            [
                factory.CreateLinearRing(
                [
                    new Coordinate(10.002, 56.002),
                    new Coordinate(10.004, 56.002),
                    new Coordinate(10.004, 56.004),
                    new Coordinate(10.002, 56.004),
                    new Coordinate(10.002, 56.002)
                ])
            ]);
    }

    private static SelectedOfferSnapshot CreateSelectedOfferSnapshot(bool optical = false) => new(
            SourceMode: "live",
            OfferId: optical ? "s2-offer-001" : "s1-offer-001",
            Collection: optical ? "sentinel-2" : "sentinel-1",
            AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            SourceIdentifier: optical ? "S2B_MSIL2A_TEST" : "S1A_IW_GRDH_1SDV_20240917T054321",
            SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
            SimulatedQuote: CreateQuote(),
            FixtureOutcomeId: null);

    private static SimulatedQuote CreateQuote() => new(
        Currency: "DKK",
        Amount: 1250m,
        Label: "Simulated quote — no payment is taken");

    private static ProviderRequestBounds CreateBounds() => new(
        maximumOffersPerSelection: 5,
        offerSearchTimeout: TimeSpan.FromSeconds(20),
        acquisitionTimeout: TimeSpan.FromSeconds(90),
        maximumPreviewWidthPixels: 1024,
        maximumPreviewHeightPixels: 1024,
        maximumPreviewBytes: 2 * 1024 * 1024);

    private static ProviderAcquisitionSucceeded CreateSucceededOutcome() => new(
        $"cdse-preview-{new string('a', 64)}",
        "S1A_IW_GRDH_1SDV_20240917T054321",
        new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
        $"preview://v1/{new string('b', 64)}.png",
        "image/png",
        1024,
        "Rendered Sentinel-1 GRD preview. No vessel-detection analysis was performed.");

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class RecordingDataProvider(ProviderAcquisitionOutcome acquisitionOutcome) : IInvestigationDataProvider
    {
        public int AcquisitionCalls { get; private set; }

        public ProviderAcquisitionRequest? AcquisitionRequest { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            AcquisitionCalls++;
            AcquisitionRequest = request;
            return Task.FromResult(acquisitionOutcome);
        }
    }
}
