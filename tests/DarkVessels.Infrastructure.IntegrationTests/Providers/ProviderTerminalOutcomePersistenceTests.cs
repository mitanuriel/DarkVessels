using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Providers;

[Collection("PostGIS")]
public sealed class ProviderTerminalOutcomePersistenceTests
{
    private static readonly Guid SelectionId = Guid.Parse("28c62cc9-fe0a-459a-a7ee-11aac3be7ecb");
    private static readonly Guid PurchaseOrderId = Guid.Parse("08e2eb5e-7d60-42bb-bb5c-4d97d3c71ea3");
    private static readonly Guid InvestigationId = Guid.Parse("4cd1fb66-4585-4f1e-95a8-a72c83f69136");
    private static readonly DateTimeOffset AcquiredAtUtc =
        new(2024, 9, 17, 5, 43, 21, TimeSpan.Zero);

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessAsync_WhenTrackedLiveOrderSucceeds_PersistsOneResultFromImmutableSelectedOffer()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var queuedAtUtc = new DateTimeOffset(2026, 11, 16, 9, 59, 59, TimeSpan.Zero);
        var acquiringAtUtc = queuedAtUtc.AddSeconds(1);
        var processingAtUtc = acquiringAtUtc.AddSeconds(1);
        var terminalAtUtc = processingAtUtc.AddSeconds(2);
        var selectedOffer = CreateSelectedOffer();
        var selection = CreateSelection();
        var order = PurchaseOrder.Create(
            id: PurchaseOrderId,
            confirmation: new CheckoutConfirmation(
                ConfirmationId: Guid.Parse("75ee7e17-2828-408c-9170-8bfb1782f8bd"),
                SelectionId: SelectionId,
                SelectedOfferId: selectedOffer.OfferId),
            ownerUserId: "buyer-a",
            organisationId: "org-alpha",
            selectedOffer,
            investigationId: InvestigationId,
            correlationId: Guid.Parse("16a528a6-ac7e-461a-9e4d-54ee34ec159f"),
            timeProvider: new FixedTimeProvider(queuedAtUtc));
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));

        await using (var database = new DataSelectionDbContext(options))
        {
            await database.Database.EnsureDeletedAsync();
            await database.Database.EnsureCreatedAsync();
            database.DataSelections.Add(selection);
            database.PurchaseOrders.Add(order);
            await database.SaveChangesAsync();

            var provider = new RecordingDataProvider(CreateSucceededOutcome());
            var processor = new ProviderTerminalOutcomeProcessor(
                provider,
                new SafeOperationalDiagnosticRecorder(
                    FixtureSafeMessageCatalog.LoadEmbedded(),
                    NullLogger<SafeOperationalDiagnosticRecorder>.Instance),
                new SequenceTimeProvider(processingAtUtc, terminalAtUtc),
                CreateBounds());

            var applied = await processor.ProcessAsync(order, selection);
            var replayApplied = await processor.ProcessAsync(order, selection);
            await database.SaveChangesAsync();

            Assert.True(applied);
            Assert.False(replayApplied);
            Assert.Equal(1, provider.AcquisitionCalls);
            var request = Assert.IsType<ProviderAcquisitionRequest>(provider.AcquisitionRequest);
            Assert.Equal(selection.StartDate, request.DateRange.Start);
            Assert.Equal(selection.EndDate, request.DateRange.End);
            Assert.Equal(order.SelectedOffer.OfferId, request.Offer.OfferId);
            Assert.Equal(
                selection.AreaOfInterest.ExteriorRing.Coordinates.Select(coordinate => (coordinate.X, coordinate.Y)),
                request.AreaOfInterest.Positions.Select(position => (position.Longitude, position.Latitude)));
        }

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var persistedOrder = await verificationDatabase.PurchaseOrders
            .AsNoTracking()
            .Include(item => item.Investigation)
            .ThenInclude(investigation => investigation.Result)
            .SingleAsync(item => item.Id == PurchaseOrderId);
        var persistedEvents = await verificationDatabase.InvestigationEvents
            .AsNoTracking()
            .Where(item => item.InvestigationId == InvestigationId)
            .OrderBy(item => item.Sequence)
            .ToArrayAsync();
        var result = Assert.IsType<InvestigationResult>(persistedOrder.Investigation.Result);

        Assert.Equal("live", persistedOrder.SelectedOffer.SourceMode);
        Assert.Equal(SelectionId, persistedOrder.SelectionId);
        Assert.Null(persistedOrder.SelectedOffer.FixtureOutcomeId);
        Assert.Equal(InvestigationState.Succeeded, persistedOrder.Investigation.State);
        Assert.Null(persistedOrder.Investigation.FixtureOutcome);
        Assert.Equal(acquiringAtUtc, persistedOrder.Investigation.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, persistedOrder.Investigation.TerminalAtUtc);
        Assert.Null(persistedOrder.Investigation.SafeMessageCode);
        Assert.Null(persistedOrder.Investigation.FailureCategory);
        Assert.Equal(InvestigationId, result.InvestigationId);
        Assert.Equal($"cdse-preview-{new string('a', 64)}", result.ResultId);
        Assert.Equal("live", result.SourceMode);
        Assert.Equal(selectedOffer.SourceIdentifier, result.SourceIdentifier);
        Assert.Equal(selectedOffer.AcquiredAtUtc, result.AcquiredAtUtc);
        Assert.Equal($"preview://v1/{new string('b', 64)}.png", result.PreviewReference);
        Assert.Equal(ProviderAcquisitionSucceeded.SafeSentinelOneProcessingSummary, result.ProcessingSummary);
        Assert.Null(result.MarkerSetId);
        Assert.Equal(
            [
                InvestigationState.Queued,
                InvestigationState.Acquiring,
                InvestigationState.Processing,
                InvestigationState.Succeeded
            ],
            persistedEvents.Select(item => item.State));
        Assert.All(persistedEvents, item =>
        {
            Assert.Equal("live", item.SourceMode);
            Assert.Null(item.FailureCategory);
            Assert.Null(item.SafeMessageCode);
        });
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
    }

    private static SelectedOfferSnapshot CreateSelectedOffer() => new(
        SourceMode: "live",
        OfferId: "s1-offer-001",
        Collection: "sentinel-1",
        AcquiredAtUtc,
        SourceIdentifier: "S1A_IW_GRDH_1SDV_20240917T054321",
        SpatialContext: new OfferSpatialContext(10, 56, 10.01, 56.01),
        SimulatedQuote: new SimulatedQuote(
            Currency: "DKK",
            Amount: 1250m,
            Label: "Simulated quote — no payment is taken"),
        FixtureOutcomeId: null);

    private static ProviderRequestBounds CreateBounds() => new(
            maximumOffersPerSelection: 1,
            offerSearchTimeout: TimeSpan.FromSeconds(20),
            acquisitionTimeout: TimeSpan.FromSeconds(90),
            maximumPreviewWidthPixels: 256,
            maximumPreviewHeightPixels: 256,
            maximumPreviewBytes: 2 * 1024 * 1024);

    private static PersistedDataSelection CreateSelection() => new()
    {
        Id = SelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "live",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10, 56),
            new Coordinate(10.01, 56),
            new Coordinate(10.01, 56.01),
            new Coordinate(10, 56.01),
            new Coordinate(10, 56)
        ])
    };

    private static ProviderAcquisitionSucceeded CreateSucceededOutcome() => new(
        $"cdse-preview-{new string('a', 64)}",
        "S1A_IW_GRDH_1SDV_20240917T054321",
        AcquiredAtUtc,
        $"preview://v1/{new string('b', 64)}.png",
        "image/png",
        1024,
        ProviderAcquisitionSucceeded.SafeSentinelOneProcessingSummary);

    private sealed class RecordingDataProvider(ProviderAcquisitionOutcome outcome) : IInvestigationDataProvider
    {
        public int AcquisitionCalls { get; private set; }

        public ProviderAcquisitionRequest? AcquisitionRequest { get; private set; }

        public Task<ProviderOfferSearchOutcome> FindOffersAsync(
            ProviderOfferSearchRequest request,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task<ProviderAcquisitionOutcome> AcquireAsync(
            ProviderAcquisitionRequest request,
            CancellationToken cancellationToken = default)
        {
            AcquisitionCalls++;
            AcquisitionRequest = request;
            return Task.FromResult(outcome);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class SequenceTimeProvider(params DateTimeOffset[] utcTimes) : TimeProvider
    {
        private readonly Queue<DateTimeOffset> _remainingUtcTimes = new(utcTimes);

        public override DateTimeOffset GetUtcNow() => _remainingUtcTimes.Dequeue();
    }
}
