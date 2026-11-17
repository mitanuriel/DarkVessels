using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Domain.Offers;
using DarkVessels.Infrastructure.Orders;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Orders;

[Collection("PostGIS")]
public sealed class PurchaseOrderReadServiceTests
{
    private static readonly Guid BuyerASelectionId = Guid.Parse("f327ff0c-414b-4429-a26f-1f919cd653c9");
    private static readonly Guid BuyerBSelectionId = Guid.Parse("de1a0b90-4a6c-41bf-b089-b9ce27adb0cc");
    private static readonly Guid BuyerCSelectionId = Guid.Parse("a495a9b3-a37f-4f0a-85c8-a86f36c51489");
    private static readonly Guid BuyerAOrderId = Guid.Parse("a5f7e20a-3da0-4aa4-864f-ec1271f4467c");
    private static readonly Guid BuyerBOrderId = Guid.Parse("7a93d9c0-7e02-45a1-b4ed-71a5e17dc52f");
    private static readonly Guid BuyerCOrderId = Guid.Parse("d077d5c1-0c5e-49e2-a3ba-9bb7778396f6");
    private static readonly Guid SucceededOrderId = Guid.Parse("6e55d43e-ef5f-49b1-9568-f422361eaa60");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenBuyerReadsOwnOrder_ReturnsItsSafeMaterializedOrder()
    {
        var service = await CreateSeededServiceAsync();

        var order = await service.FindVisibleAsync(
            BuyerAOrderId,
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer));

        Assert.NotNull(order);
        Assert.Equal(BuyerAOrderId, order.Id);
        Assert.Equal("buyer-a", order.OwnerUserId);
        Assert.Equal("fixture-s1-buyer-a", order.SelectedOffer.SourceIdentifier);
        Assert.Equal(InvestigationState.Queued, order.Investigation.State);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenBuyerReadsAnotherBuyerOrderInTheSameOrganisation_ReturnsNoOrder()
    {
        var service = await CreateSeededServiceAsync();

        var order = await service.FindVisibleAsync(
            BuyerBOrderId,
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer));

        Assert.Null(order);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenAnalystReadsSameOrganisationOrder_ReturnsItButNotAnotherOrganisationOrder()
    {
        var service = await CreateSeededServiceAsync();
        var analyst = new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst);

        var sameOrganisationOrder = await service.FindVisibleAsync(BuyerBOrderId, analyst);
        var otherOrganisationOrder = await service.FindVisibleAsync(BuyerCOrderId, analyst);

        Assert.NotNull(sameOrganisationOrder);
        Assert.Equal(BuyerBOrderId, sameOrganisationOrder.Id);
        Assert.Null(otherOrganisationOrder);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenRequesterIsCrossOrganisationBuyerOrPlatformOperator_ReturnsNoCustomerOrder()
    {
        var service = await CreateSeededServiceAsync();

        var crossOrganisationOrder = await service.FindVisibleAsync(
            BuyerAOrderId,
            new RequestingUser("buyer-c", "org-beta", PlatformRole.Buyer));
        var operatorOrder = await service.FindVisibleAsync(
            BuyerAOrderId,
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator));

        Assert.Null(crossOrganisationOrder);
        Assert.Null(operatorOrder);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenBuyerOrSameOrganisationAnalystReadsSucceededOrder_MaterializesItsResult()
    {
        var service = await CreateSeededServiceAsync();

        var buyerOrder = await service.FindVisibleAsync(
            SucceededOrderId,
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer));
        var analystOrder = await service.FindVisibleAsync(
            SucceededOrderId,
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst));

        var buyerResult = Assert.IsType<InvestigationResult>(buyerOrder?.Investigation.Result);
        var analystResult = Assert.IsType<InvestigationResult>(analystOrder?.Investigation.Result);

        Assert.Equal(InvestigationState.Succeeded, buyerOrder!.Investigation.State);
        Assert.Equal("fixture-s2-result-review", buyerResult.SourceIdentifier);
        Assert.Equal("fixture://v1/previews/fixture-s1-demo.svg", buyerResult.PreviewReference);
        Assert.Equal("fixture-s2-result-review", analystResult.SourceIdentifier);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ListVisibleAsync_WhenBuyerOrAnalystReadsOrders_AppliesTheSameOwnershipBoundary()
    {
        var service = await CreateSeededServiceAsync();

        var buyerOrders = await service.ListVisibleAsync(
            new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer));
        var analystOrders = await service.ListVisibleAsync(
            new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst));
        var operatorOrders = await service.ListVisibleAsync(
            new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator));

        Assert.Equal([SucceededOrderId, BuyerAOrderId], buyerOrders.Select(order => order.OrderId));
        Assert.Equal([SucceededOrderId, BuyerBOrderId, BuyerAOrderId], analystOrders.Select(order => order.OrderId));
        Assert.Empty(operatorOrders);
    }

    private static async Task<PurchaseOrderReadService> CreateSeededServiceAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.OperationalReviews.ExecuteDeleteAsync();
        await database.InvestigationEvents.ExecuteDeleteAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();

        database.DataSelections.AddRange(
            CreateSelection(BuyerASelectionId, "buyer-a", "org-alpha"),
            CreateSelection(BuyerBSelectionId, "buyer-b", "org-alpha"),
            CreateSelection(BuyerCSelectionId, "buyer-c", "org-beta"));
        database.PurchaseOrders.AddRange(
            CreateOrder(BuyerAOrderId, BuyerASelectionId, "buyer-a", "org-alpha"),
            CreateOrder(BuyerBOrderId, BuyerBSelectionId, "buyer-b", "org-alpha"),
            CreateOrder(BuyerCOrderId, BuyerCSelectionId, "buyer-c", "org-beta"),
            CreateSucceededOrder(SucceededOrderId, BuyerASelectionId, "buyer-a", "org-alpha"));
        await database.SaveChangesAsync();

        return new PurchaseOrderReadService(options);
    }

    private static PersistedDataSelection CreateSelection(Guid id, string ownerUserId, string organisationId) => new()
    {
        Id = id,
        OwnerUserId = ownerUserId,
        OrganisationId = organisationId,
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10.0000, 56.0000),
            new Coordinate(10.0020, 56.0000),
            new Coordinate(10.0020, 56.0020),
            new Coordinate(10.0000, 56.0020),
            new Coordinate(10.0000, 56.0000)
        ])
    };

    private static PurchaseOrder CreateOrder(
        Guid orderId,
        Guid selectionId,
        string ownerUserId,
        string organisationId) => PurchaseOrder.Create(
        id: orderId,
        confirmation: new CheckoutConfirmation(
            ConfirmationId: Guid.NewGuid(),
            SelectionId: selectionId,
            SelectedOfferId: $"offer-fixture-s1-{ownerUserId}"),
        ownerUserId: ownerUserId,
        organisationId: organisationId,
        selectedOffer: new SelectedOfferSnapshot(
            SourceMode: "fixture",
            OfferId: $"offer-fixture-s1-{ownerUserId}",
            Collection: "sentinel-1",
            AcquiredAtUtc: new DateTimeOffset(2024, 9, 17, 5, 43, 21, TimeSpan.Zero),
            SourceIdentifier: $"fixture-s1-{ownerUserId}",
            SpatialContext: new OfferSpatialContext(10.0000, 56.0000, 10.0100, 56.0100),
            SimulatedQuote: new SimulatedQuote(
                Currency: "DKK",
                Amount: 1250m,
                Label: "Simulated quote — no payment is taken"),
            FixtureOutcomeId: "outcome-success-s1"),
        investigationId: Guid.NewGuid(),
        correlationId: Guid.NewGuid(),
        timeProvider: new FixedTimeProvider(new DateTimeOffset(2026, 11, 11, 14, 59, 0, TimeSpan.Zero)));

    private static PurchaseOrder CreateSucceededOrder(
        Guid orderId,
        Guid selectionId,
        string ownerUserId,
        string organisationId)
    {
        var order = CreateOrder(orderId, selectionId, ownerUserId, organisationId);
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 11, 15, 0, 0, TimeSpan.Zero);
        order.Investigation.StartAcquiring(new FixedTimeProvider(acquiringAtUtc));
        order.Investigation.StartProcessing(new FixedTimeProvider(acquiringAtUtc.AddSeconds(1)));
        order.Investigation.CompleteSucceeded(
            new FixedTimeProvider(acquiringAtUtc.AddSeconds(3)),
            InvestigationResult.Create(
                resultId: "fixture-result-review",
                sourceMode: "fixture",
                sourceIdentifier: "fixture-s2-result-review",
                acquiredAtUtc: new DateTimeOffset(2024, 9, 19, 10, 15, 0, TimeSpan.Zero),
                previewReference: "fixture://v1/previews/fixture-s1-demo.svg",
                processingSummary: "Simulated fixture processing; no vessel-detection model was run.",
                markerSetId: "markers-fixture-s1-success"));
        return order;
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
