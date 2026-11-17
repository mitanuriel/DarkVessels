using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

[Collection("PostGIS")]
public sealed class FixtureInvestigationProcessorTests
{
    private static readonly Guid InvestigationId = Guid.Parse("b4e13f66-24f0-4dc4-bdcf-42db967a1126");
    private static readonly Guid PurchaseOrderId = Guid.Parse("78a0bc0e-d211-464b-8e88-2e5c846f4a67");
    private static readonly Guid SelectionId = Guid.Parse("855de89f-7941-4abd-8f01-4292f5b1112b");
    private static readonly Guid FailedInvestigationId = Guid.Parse("20383a59-3878-4936-ab5e-71aee5d6ed78");
    private static readonly Guid FailedPurchaseOrderId = Guid.Parse("71365b7d-b171-4d48-a7c4-bbd86cf5518f");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenQueuedOpaqueNoDataFixtureOutcomeExists_PersistsTerminalOutcomeAndIgnoresRepeatDelivery()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 2, 13, 0, 0, TimeSpan.Zero);
        var terminalAtUtc = acquiringAtUtc.AddSeconds(3);

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureDeletedAsync();
            await setupDatabase.Database.EnsureCreatedAsync();

            setupDatabase.DataSelections.Add(CreateSelection());
            setupDatabase.PurchaseOrders.Add(PurchaseOrder.Create(
                id: PurchaseOrderId,
                confirmation: new CheckoutConfirmation(
                    ConfirmationId: Guid.Parse("811eb87c-08e8-4665-a0c3-a6090a3b0e4e"),
                    SelectionId: SelectionId,
                    SelectedOfferId: "offer-fixture-s1-no-data-001"),
                ownerUserId: "buyer-a",
                organisationId: "org-alpha",
                selectedOffer: new SelectedOfferSnapshot(
                    SourceMode: "fixture",
                    OfferId: "offer-fixture-s1-no-data-001",
                    Collection: "sentinel-1",
                    AcquiredAtUtc: new DateTimeOffset(2024, 9, 22, 5, 43, 21, TimeSpan.Zero),
                    SourceIdentifier: "fixture-s1-no-data-001",
                    SpatialContext: new OfferSpatialContext(10.06, 56, 10.07, 56.01),
                    SimulatedQuote: new SimulatedQuote(
                        Currency: "DKK",
                        Amount: 1200m,
                        Label: "Simulated quote — no payment is taken"),
                    FixtureOutcomeId: "outcome-no-data"),
                investigationId: InvestigationId,
                correlationId: Guid.Parse("ebd35d3a-6fe8-42e6-bce8-9d5749bd1d3f"),
                timeProvider: new FixedTimeProvider(acquiringAtUtc.AddSeconds(-1))));
            await setupDatabase.SaveChangesAsync();
        }

        var processor = new FixtureInvestigationProcessor(
            options,
            new SequenceTimeProvider(acquiringAtUtc, terminalAtUtc),
            FixtureOutcomeCatalog.LoadEmbedded());

        var firstDeliveryProcessed = await processor.ProcessOneAsync();
        var repeatedDeliveryProcessed = await processor.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var reloaded = await verificationDatabase.Investigations
            .Include(investigation => investigation.PerformanceEvidence)
            .SingleAsync(investigation => investigation.Id == InvestigationId);

        Assert.True(firstDeliveryProcessed);
        Assert.False(repeatedDeliveryProcessed);
        Assert.Equal(InvestigationState.NoData, reloaded.State);
        Assert.Equal(PurchaseOrderId, reloaded.PurchaseOrderId);
        Assert.Equal("fixture", reloaded.SourceMode);
        Assert.Equal("outcome-no-data", reloaded.FixtureOutcome);
        Assert.Equal("no_matching_renderable_result", reloaded.SafeMessageCode);
        Assert.Null(reloaded.FailureCategory);
        Assert.Equal(acquiringAtUtc, reloaded.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, reloaded.TerminalAtUtc);
        var evidence = Assert.IsType<InvestigationPerformanceEvidence>(reloaded.PerformanceEvidence);
        Assert.Null(evidence.CatalogueQueryDuration);
        Assert.Null(evidence.AcquisitionDuration);
        Assert.Null(evidence.ProcessingDuration);
        Assert.Null(evidence.TotalJobDuration);
        Assert.Null(evidence.ProductCount);
        Assert.Null(evidence.TransferredOrProducedByteCount);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenQueuedSuccessFixtureOutcomeExists_PersistsOneResultWithSelectedOfferProvenance()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var investigationId = Guid.Parse("5d13b0d5-014e-4ff7-a520-0cd158551d71");
        var purchaseOrderId = Guid.Parse("1c0bb4e4-caa1-48a9-92e8-9c37834c7a72");
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 15, 0, TimeSpan.Zero);
        var processingAtUtc = acquiringAtUtc.AddSeconds(1);
        var terminalAtUtc = acquiringAtUtc.AddSeconds(3);

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureDeletedAsync();
            await setupDatabase.Database.EnsureCreatedAsync();

            setupDatabase.DataSelections.Add(CreateSelection(["sentinel-2"]));
            setupDatabase.PurchaseOrders.Add(PurchaseOrder.Create(
                id: purchaseOrderId,
                confirmation: new CheckoutConfirmation(
                    ConfirmationId: Guid.Parse("de2fbc27-b347-4db3-abaf-9f476bf03710"),
                    SelectionId: SelectionId,
                    SelectedOfferId: "offer-fixture-s2-001"),
                ownerUserId: "buyer-a",
                organisationId: "org-alpha",
                selectedOffer: new SelectedOfferSnapshot(
                    SourceMode: "fixture",
                    OfferId: "offer-fixture-s2-001",
                    Collection: "sentinel-2",
                    AcquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                    SourceIdentifier: "fixture-s2-dk-001",
                    SpatialContext: new OfferSpatialContext(10.02, 56, 10.03, 56.01),
                    SimulatedQuote: new SimulatedQuote(
                        Currency: "DKK",
                        Amount: 1100m,
                        Label: "Simulated quote — no payment is taken"),
                    FixtureOutcomeId: "outcome-success-s1"),
                investigationId: investigationId,
                correlationId: Guid.Parse("8bbff41d-cb2e-4db9-a2be-c2221011d80b"),
                timeProvider: new FixedTimeProvider(acquiringAtUtc.AddSeconds(-1))));
            await setupDatabase.SaveChangesAsync();
        }

        var processor = new FixtureInvestigationProcessor(
            options,
            new SequenceTimeProvider(acquiringAtUtc, processingAtUtc, terminalAtUtc),
            FixtureOutcomeCatalog.LoadEmbedded());

        var firstDeliveryProcessed = await processor.ProcessOneAsync();
        var repeatedDeliveryProcessed = await processor.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var reloaded = await verificationDatabase.Investigations
            .Include(investigation => investigation.Result)
            .SingleAsync(investigation => investigation.Id == investigationId);
        var result = Assert.IsType<InvestigationResult>(reloaded.Result);

        Assert.True(firstDeliveryProcessed);
        Assert.False(repeatedDeliveryProcessed);
        Assert.Equal(InvestigationState.Succeeded, reloaded.State);
        Assert.Equal(purchaseOrderId, reloaded.PurchaseOrderId);
        Assert.Equal(acquiringAtUtc, reloaded.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, reloaded.TerminalAtUtc);
        Assert.Null(reloaded.SafeMessageCode);
        Assert.Null(reloaded.FailureCategory);
        Assert.Equal(investigationId, result.InvestigationId);
        Assert.Equal("fixture-result-s1-success", result.ResultId);
        Assert.Equal("fixture", result.SourceMode);
        Assert.Equal("fixture-s2-dk-001", result.SourceIdentifier);
        Assert.Equal(new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero), result.AcquiredAtUtc);
        Assert.Equal("fixture://v1/previews/fixture-s1-demo.svg", result.PreviewReference);
        Assert.Equal("Simulated fixture processing; no vessel-detection model was run.", result.ProcessingSummary);
        Assert.Equal("markers-fixture-s1-success", result.MarkerSetId);
        Assert.Equal(1, await verificationDatabase.InvestigationResults.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenQueuedOpaqueFailureOutcomeExists_PersistsNormalisedTerminalFailureAndNoResult()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 17, 15, 0, TimeSpan.Zero);
        var terminalAtUtc = acquiringAtUtc.AddSeconds(3);

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureDeletedAsync();
            await setupDatabase.Database.EnsureCreatedAsync();

            setupDatabase.DataSelections.Add(CreateSelection());
            setupDatabase.PurchaseOrders.Add(PurchaseOrder.Create(
                id: FailedPurchaseOrderId,
                confirmation: new CheckoutConfirmation(
                    ConfirmationId: Guid.Parse("de2b6536-cf21-4c79-a23f-c6eeaea5553b"),
                    SelectionId: SelectionId,
                    SelectedOfferId: "offer-fixture-s1-failure-timeout"),
                ownerUserId: "buyer-a",
                organisationId: "org-alpha",
                selectedOffer: new SelectedOfferSnapshot(
                    SourceMode: "fixture",
                    OfferId: "offer-fixture-s1-failure-timeout",
                    Collection: "sentinel-1",
                    AcquiredAtUtc: new DateTimeOffset(2024, 9, 22, 5, 43, 21, TimeSpan.Zero),
                    SourceIdentifier: "fixture-s1-failure-timeout",
                    SpatialContext: new OfferSpatialContext(10.06, 56, 10.07, 56.01),
                    SimulatedQuote: new SimulatedQuote(
                        Currency: "DKK",
                        Amount: 1200m,
                        Label: "Simulated quote — no payment is taken"),
                    FixtureOutcomeId: "failure-timeout"),
                investigationId: FailedInvestigationId,
                correlationId: Guid.Parse("eb8b9a86-8c6e-4341-95ba-5367e6d4636c"),
                timeProvider: new FixedTimeProvider(acquiringAtUtc.AddSeconds(-1))));
            await setupDatabase.SaveChangesAsync();
        }

        var processor = new FixtureInvestigationProcessor(
            options,
            new SequenceTimeProvider(acquiringAtUtc, terminalAtUtc),
            FixtureOutcomeCatalog.LoadEmbedded());

        var firstDeliveryProcessed = await processor.ProcessOneAsync();
        var repeatedDeliveryProcessed = await processor.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var reloaded = await verificationDatabase.Investigations
            .SingleAsync(investigation => investigation.Id == FailedInvestigationId);

        Assert.True(firstDeliveryProcessed);
        Assert.False(repeatedDeliveryProcessed);
        Assert.Equal(InvestigationState.Failed, reloaded.State);
        Assert.Equal(FailedPurchaseOrderId, reloaded.PurchaseOrderId);
        Assert.Equal("fixture", reloaded.SourceMode);
        Assert.Equal("failure-timeout", reloaded.FixtureOutcome);
        Assert.Equal("timeout", reloaded.FailureCategory);
        Assert.Equal("source_request_timed_out", reloaded.SafeMessageCode);
        Assert.Equal(acquiringAtUtc, reloaded.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, reloaded.TerminalAtUtc);
        Assert.Equal(0, await verificationDatabase.InvestigationResults.CountAsync());
    }

    private static PersistedDataSelection CreateSelection(string[]? requestedCollections = null) => new()
    {
        Id = SelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = requestedCollections ?? ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10.06, 56),
            new Coordinate(10.07, 56),
            new Coordinate(10.07, 56.01),
            new Coordinate(10.06, 56.01),
            new Coordinate(10.06, 56)
        ])
    };

    private sealed class SequenceTimeProvider(params DateTimeOffset[] utcTimes) : TimeProvider
    {
        private readonly Queue<DateTimeOffset> _remainingUtcTimes = new(utcTimes);

        public override DateTimeOffset GetUtcNow() => _remainingUtcTimes.Dequeue();
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
