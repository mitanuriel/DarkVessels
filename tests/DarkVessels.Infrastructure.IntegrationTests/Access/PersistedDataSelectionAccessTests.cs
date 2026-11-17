using DarkVessels.Domain.Access;
using DarkVessels.Infrastructure.Access;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Access;

[Collection("PostGIS")]
public sealed class PersistedDataSelectionAccessTests
{
    private static readonly Guid BuyerASelectionId = Guid.Parse("62b76b9a-3aa6-4c9f-83b8-21e44f3c8a11");
    private static readonly Guid BuyerBSelectionId = Guid.Parse("a66eaf2f-80f9-4e1c-abcd-2385bc02cf12");
    private static readonly Guid BuyerCSelectionId = Guid.Parse("cc46117e-8f73-4ce0-958f-ae1d7e26db13");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ListVisibleAsync_WhenRequesterIsBuyer_ReturnsOnlyTheirOwnSelection()
    {
        var service = await CreateSeededServiceAsync();
        var buyerA = new RequestingUser("buyer-a", "org-alpha", PlatformRole.Buyer);

        var visible = await service.ListVisibleAsync(buyerA);

        Assert.Equal([BuyerASelectionId], visible.Select(selection => selection.Id));
        Assert.Null(await service.FindVisibleAsync(BuyerBSelectionId, buyerA));
        Assert.Null(await service.FindVisibleAsync(BuyerCSelectionId, buyerA));
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ListVisibleAsync_WhenRequesterIsMaritimeAnalyst_ReturnsTheirOrganisationSelectionsOnly()
    {
        var service = await CreateSeededServiceAsync();
        var analystA = new RequestingUser("analyst-a", "org-alpha", PlatformRole.MaritimeAnalyst);

        var visible = await service.ListVisibleAsync(analystA);

        Assert.Equal(
            new[] { BuyerASelectionId, BuyerBSelectionId }.OrderBy(selectionId => selectionId),
            visible.Select(selection => selection.Id).OrderBy(selectionId => selectionId));
        Assert.Null(await service.FindVisibleAsync(BuyerCSelectionId, analystA));
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenRequesterBelongsToAnotherOrganisation_ReturnsNoCustomerSelection()
    {
        var service = await CreateSeededServiceAsync();
        var buyerC = new RequestingUser("buyer-c", "org-beta", PlatformRole.Buyer);

        var visible = await service.ListVisibleAsync(buyerC);

        Assert.Equal([BuyerCSelectionId], visible.Select(selection => selection.Id));
        Assert.Null(await service.FindVisibleAsync(BuyerASelectionId, buyerC));
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task FindVisibleAsync_WhenRequesterIsPlatformOperator_ReturnsNoCustomerSelection()
    {
        var service = await CreateSeededServiceAsync();
        var operatorA = new RequestingUser("operator-a", "platform", PlatformRole.PlatformOperator);

        var visible = await service.ListVisibleAsync(operatorA);

        Assert.Empty(visible);
        Assert.Null(await service.FindVisibleAsync(BuyerASelectionId, operatorA));
    }

    private static async Task<DataSelectionReadService> CreateSeededServiceAsync()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);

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
        await database.SaveChangesAsync();

        return new DataSelectionReadService(options);
    }

    private static PersistedDataSelection CreateSelection(Guid id, string ownerUserId, string organisationId) => new()
    {
        Id = id,
        OwnerUserId = ownerUserId,
        OrganisationId = organisationId,
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = GeometryFactory.Default.CreatePolygon(
        [
            new Coordinate(10.0000, 56.0000),
            new Coordinate(10.0020, 56.0000),
            new Coordinate(10.0020, 56.0020),
            new Coordinate(10.0000, 56.0020),
            new Coordinate(10.0000, 56.0000)
        ])
    };
}
