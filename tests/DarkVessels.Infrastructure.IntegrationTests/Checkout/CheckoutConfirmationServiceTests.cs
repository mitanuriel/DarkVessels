using System.Collections.Concurrent;
using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.Checkout;
using DarkVessels.Infrastructure.IntegrationTests.Selections;
using DarkVessels.Infrastructure.Offers;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Checkout;

[Collection("PostGIS")]
public sealed class CheckoutConfirmationServiceTests
{
    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenBuyerRepeatsOneValidConfirmation_CreatesOneLinkedQueuedOrderAndInvestigation()
    {
        var options = await ResetDatabaseAsync();
        var selectionId = Guid.Parse("94210988-e718-48fc-9db1-d5ea2a01f787");
        await SeedSelectionAsync(options, selectionId, "selection-valid-both", "buyer-a", "org-alpha");
        var orderId = Guid.Parse("d19a9b5b-ba65-446c-b3fa-9f9f4f36cb4a");
        var investigationId = Guid.Parse("d325e813-0e37-4ef9-a370-3b81a9c7ac39");
        var correlationId = Guid.Parse("55b9953b-29ae-43eb-b7da-dc07d2e4107b");
        var generatedIds = new Queue<Guid>([orderId, investigationId, correlationId]);
        var service = new CheckoutConfirmationService(
            options,
            FixtureOfferCatalog.LoadEmbedded(),
            generatedIds.Dequeue);
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("9d06a2a1-c313-4be9-91ed-f5664d7f2f79"),
            SelectionId: selectionId,
            SelectedOfferId: "offer-fixture-s1-002");
        var buyer = new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer);

        var first = await service.ConfirmAsync(buyer, confirmation);
        var repeated = await service.ConfirmAsync(buyer, confirmation);

        Assert.True(first.IsConfirmed);
        Assert.True(repeated.IsConfirmed);
        Assert.Equal(orderId, first.OrderId);
        Assert.Equal(first.OrderId, repeated.OrderId);
        Assert.Empty(generatedIds);

        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .Include(candidate => candidate.Investigation)
            .SingleAsync();

        Assert.Equal(orderId, order.Id);
        Assert.Equal(selectionId, order.SelectionId);
        Assert.Equal("buyer-a", order.OwnerUserId);
        Assert.Equal("org-alpha", order.OrganisationId);
        Assert.Equal(confirmation.ConfirmationId, order.CheckoutConfirmationId);
        Assert.Equal("offer-fixture-s1-002", order.SelectedOffer.OfferId);
        Assert.Equal("fixture", order.SelectedOffer.SourceMode);
        Assert.Equal("DKK", order.SelectedOffer.SimulatedQuote.Currency);
        Assert.Equal(1250m, order.SelectedOffer.SimulatedQuote.Amount);
        Assert.Equal("outcome-success-s1", order.SelectedOffer.FixtureOutcomeId);
        Assert.Equal(investigationId, order.Investigation.Id);
        Assert.Equal(correlationId, order.Investigation.CorrelationId);
        Assert.Equal(orderId, order.Investigation.PurchaseOrderId);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
        Assert.Equal("fixture", order.Investigation.SourceMode);
        Assert.Equal("outcome-success-s1", order.Investigation.FixtureOutcome);
        Assert.Equal(1, await database.PurchaseOrders.CountAsync());
        Assert.Equal(1, await database.Investigations.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenValidUnmatchedFixtureRequestUsesGeneratedOption_CreatesQueuedDemonstrationOrder()
    {
        var options = await ResetDatabaseAsync();
        var selectionId = Guid.Parse("83f4f418-192c-47da-82c8-3a52a9152f03");
        await SeedSelectionAsync(
            options,
            selectionId,
            "selection-valid-s1",
            "buyer-a",
            "org-alpha",
            startDate: new DateOnly(2026, 9, 27),
            endDate: new DateOnly(2026, 10, 27));
        var generatedIds = new Queue<Guid>(
        [
            Guid.Parse("239e5e0c-01cb-4dfd-944f-6d6d26488b06"),
            Guid.Parse("f520575c-fdb0-4290-b62f-ccfc52d9c927"),
            Guid.Parse("747b6c65-756d-4fc9-83d8-a12ed3e04de4")
        ]);
        var discovery = new FixtureDemonstrationOfferDiscoveryService(
            FixtureOfferCatalog.LoadEmbedded(),
            new DateRangeLimit(31),
            new AllowedCollections(["sentinel-1", "sentinel-2"]));
        var service = new CheckoutConfirmationService(options, discovery, generatedIds.Dequeue);
        var selectedOfferId = $"offer-fixture-demonstration-{selectionId:N}-s1";

        var result = await service.ConfirmAsync(
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer),
            new CheckoutConfirmation(
                Guid.Parse("4b0a801b-c3cb-4b4a-a513-d63bb91f2df2"),
                selectionId,
                selectedOfferId));

        Assert.True(result.IsConfirmed);
        Assert.Empty(generatedIds);

        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .Include(candidate => candidate.Investigation)
            .SingleAsync();
        Assert.Equal(selectionId, order.SelectionId);
        Assert.Equal(selectedOfferId, order.SelectedOffer.OfferId);
        Assert.Equal("fixture-demonstration-83f4f418192c47da82c83a52a9152f03-s1", order.SelectedOffer.SourceIdentifier);
        Assert.Equal("outcome-no-data", order.SelectedOffer.FixtureOutcomeId);
        Assert.Equal("outcome-no-data", order.Investigation.FixtureOutcome);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenTwoBuyersConfirmTheSameCheckoutConcurrently_ReturnsOneOrderThroughUniqueConstraintRecovery()
    {
        var options = await ResetDatabaseAsync();
        var selectionId = Guid.Parse("b1bfe6c1-43b3-49c4-b86d-55d0e63b16ea");
        await SeedSelectionAsync(options, selectionId, "selection-valid-s1", "buyer-a", "org-alpha");
        using var discoveryBarrier = new Barrier(participantCount: 2);
        var synchronisedDiscovery = new SynchronizedFixtureOfferDiscoveryService(
            FixtureOfferCatalog.LoadEmbedded(),
            discoveryBarrier);
        var generatedIds = new ConcurrentQueue<Guid>(
        [
            Guid.Parse("fd41ec2e-d3cf-4714-bd99-f0a38d8383ca"),
            Guid.Parse("c0a5f1ee-d18f-4fb2-a381-6d4ce8a61c92"),
            Guid.Parse("16ee2a24-7a27-4328-aa9c-88c4ff1a8d64"),
            Guid.Parse("e3e44d56-f2ed-41d9-a33c-b0f2ba5f9206"),
            Guid.Parse("34a857cd-0a6b-4b7a-a51c-67c9b02bcaae"),
            Guid.Parse("b28b1c93-6534-4e5c-bb31-da08eff8c3a8")
        ]);
        Guid NextId() => generatedIds.TryDequeue(out var id)
            ? id
            : throw new InvalidOperationException("The concurrent checkout consumed too many IDs.");
        var firstService = new CheckoutConfirmationService(options, synchronisedDiscovery, NextId);
        var secondService = new CheckoutConfirmationService(options, synchronisedDiscovery, NextId);
        var confirmation = new CheckoutConfirmation(
            ConfirmationId: Guid.Parse("d6e3d042-0341-417d-8490-aa2b5e810251"),
            SelectionId: selectionId,
            SelectedOfferId: "offer-fixture-s1-001");
        var buyer = new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer);

        var results = await Task.WhenAll(
                Task.Run(() => firstService.ConfirmAsync(buyer, confirmation)),
                Task.Run(() => secondService.ConfirmAsync(buyer, confirmation)))
            .WaitAsync(TimeSpan.FromSeconds(30));

        Assert.Equal(2, synchronisedDiscovery.CallCount);
        Assert.All(results, result => Assert.True(result.IsConfirmed));
        var returnedOrderId = Assert.Single(results.Select(result => result.OrderId).Distinct());
        Assert.NotNull(returnedOrderId);
        Assert.Empty(generatedIds);

        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .Include(candidate => candidate.Investigation)
            .SingleAsync();

        Assert.Equal(returnedOrderId, order.Id);
        Assert.Equal(confirmation.ConfirmationId, order.CheckoutConfirmationId);
        Assert.Equal(selectionId, order.SelectionId);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
        Assert.Equal(1, await database.PurchaseOrders.CountAsync());
        Assert.Equal(1, await database.Investigations.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenNoOfferOrUnknownOfferIsRequested_PersistsNeitherOrderNorInvestigation()
    {
        var options = await ResetDatabaseAsync();
        var noOfferSelectionId = Guid.Parse("cd7f47a8-d6be-4e6e-9a8e-dc58f90156b3");
        var validSelectionId = Guid.Parse("4a9b312f-b2d1-4327-a099-c9364a44c865");
        await SeedSelectionAsync(options, noOfferSelectionId, "selection-no-offer", "buyer-a", "org-alpha");
        await SeedSelectionAsync(options, validSelectionId, "selection-valid-s1", "buyer-a", "org-alpha");
        var service = new CheckoutConfirmationService(
            options,
            FixtureOfferCatalog.LoadEmbedded(),
            () => throw new InvalidOperationException("No ID must be generated for an unavailable checkout."));
        var buyer = new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer);

        var noOffer = await service.ConfirmAsync(
            buyer,
            new CheckoutConfirmation(Guid.NewGuid(), noOfferSelectionId, "offer-fixture-s1-001"));
        var unknownOffer = await service.ConfirmAsync(
            buyer,
            new CheckoutConfirmation(Guid.NewGuid(), validSelectionId, "offer-not-in-catalogue"));

        Assert.False(noOffer.IsConfirmed);
        Assert.False(unknownOffer.IsConfirmed);

        await using var database = new DataSelectionDbContext(options);
        Assert.Equal(0, await database.PurchaseOrders.CountAsync());
        Assert.Equal(0, await database.Investigations.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenBuyerCannotSeeTheSelection_PersistsNeitherOrderNorInvestigation()
    {
        var options = await ResetDatabaseAsync();
        var selectionId = Guid.Parse("734d90e8-211e-4697-890f-cc6435a2e833");
        await SeedSelectionAsync(options, selectionId, "selection-valid-s1", "buyer-a", "org-alpha");
        var service = new CheckoutConfirmationService(
            options,
            FixtureOfferCatalog.LoadEmbedded(),
            () => throw new InvalidOperationException("No ID must be generated for an invisible selection."));

        var result = await service.ConfirmAsync(
            new RequestingUser("buyer-b", "org-alpha", PlatformRole.Buyer),
            new CheckoutConfirmation(Guid.NewGuid(), selectionId, "offer-fixture-s1-001"));

        Assert.False(result.IsConfirmed);

        await using var database = new DataSelectionDbContext(options);
        Assert.Equal(0, await database.PurchaseOrders.CountAsync());
        Assert.Equal(0, await database.Investigations.CountAsync());
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ConfirmAsync_WhenSameOrganisationAnalystConfirmsVisibleSelection_DerivesTheNewOrderOwnerFromTheAnalyst()
    {
        var options = await ResetDatabaseAsync();
        var selectionId = Guid.Parse("a2ba1d6f-9ccc-40fa-942c-2fa2dd1fde8d");
        await SeedSelectionAsync(options, selectionId, "selection-valid-s1", "buyer-a", "org-alpha");
        var orderId = Guid.Parse("d872609d-4532-4bc0-adc9-c66ef4bbfbc1");
        var service = new CheckoutConfirmationService(
            options,
            FixtureOfferCatalog.LoadEmbedded(),
            new Queue<Guid>(
            [
                orderId,
                Guid.Parse("d2330bd2-ee2c-40a7-8fda-cc2a1fac40a8"),
                Guid.Parse("4cb4e74c-a541-42f6-8df3-11c2a3d5340b")
            ]).Dequeue);

        var result = await service.ConfirmAsync(
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst),
            new CheckoutConfirmation(Guid.NewGuid(), selectionId, "offer-fixture-s1-001"));

        Assert.True(result.IsConfirmed);
        Assert.Equal(orderId, result.OrderId);

        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders.SingleAsync();
        Assert.Equal("analyst-a", order.OwnerUserId);
        Assert.Equal("org-alpha", order.OrganisationId);
    }

    private static async Task<DbContextOptions<DataSelectionDbContext>> ResetDatabaseAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureDeletedAsync();
        await database.Database.EnsureCreatedAsync();
        return options;
    }

    private static async Task SeedSelectionAsync(
        DbContextOptions<DataSelectionDbContext> options,
        Guid id,
        string fixtureCaseId,
        string ownerUserId,
        string organisationId,
        DateOnly? startDate = null,
        DateOnly? endDate = null,
        string[]? requestedCollections = null)
    {
        var dates = SpatialFixtureLoader.LoadDates(fixtureCaseId);
        var polygon = SpatialFixtureLoader.LoadStructuralPolygon(fixtureCaseId);
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);
        var selection = new PersistedDataSelection
        {
            Id = id,
            OwnerUserId = ownerUserId,
            OrganisationId = organisationId,
            SourceMode = "fixture",
            StartDate = startDate ?? dates.StartDate,
            EndDate = endDate ?? dates.EndDate,
            RequestedCollections = requestedCollections
                ?? SpatialFixtureLoader.LoadRequestedCollections(fixtureCaseId).Values.ToArray(),
            AreaOfInterest = geometryFactory.CreatePolygon(
                polygon.Positions
                    .Select(position => new Coordinate(position.Longitude, position.Latitude))
                    .ToArray())
        };

        await using var database = new DataSelectionDbContext(options);
        database.DataSelections.Add(selection);
        await database.SaveChangesAsync();
    }

    private sealed class SynchronizedFixtureOfferDiscoveryService(
        IDataSelectionOfferDiscoveryService inner,
        Barrier barrier) : IDataSelectionOfferDiscoveryService
    {
        private int _callCount;

        public int CallCount => _callCount;

        public FixtureOfferSearchResult Discover(PersistedDataSelection selection)
        {
            Interlocked.Increment(ref _callCount);
            if (!barrier.SignalAndWait(TimeSpan.FromSeconds(15)))
            {
                throw new TimeoutException("The paired checkout confirmation did not reach offer discovery.");
            }

            return inner.Discover(selection);
        }
    }
}
