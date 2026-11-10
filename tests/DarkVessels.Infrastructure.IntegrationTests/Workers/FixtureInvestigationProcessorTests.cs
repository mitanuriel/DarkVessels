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
                investigationId: InvestigationId));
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
            .SingleAsync(investigation => investigation.Id == InvestigationId);

        Assert.True(firstDeliveryProcessed);
        Assert.False(repeatedDeliveryProcessed);
        Assert.Equal(InvestigationState.NoData, reloaded.State);
        Assert.Equal(PurchaseOrderId, reloaded.PurchaseOrderId);
        Assert.Equal("fixture", reloaded.SourceMode);
        Assert.Equal("outcome-no-data", reloaded.FixtureOutcome);
        Assert.Equal("no_matching_renderable_result", reloaded.SafeMessageCode);
        Assert.Equal(acquiringAtUtc, reloaded.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, reloaded.TerminalAtUtc);
    }

    private static PersistedDataSelection CreateSelection() => new()
    {
        Id = SelectionId,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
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
}
