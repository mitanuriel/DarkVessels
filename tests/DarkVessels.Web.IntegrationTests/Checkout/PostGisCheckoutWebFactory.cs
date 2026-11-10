using DarkVessels.Domain.Checkout;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Web.IntegrationTests.Checkout;

public sealed class PostGisCheckoutWebFactory : PostGisSelectionWebFactory
{
    public static readonly Guid CheckoutSelectionId = Guid.Parse("b0c826ca-46f1-4f38-8efd-9c89cdb1d125");
    public static readonly Guid NoOfferSelectionId = Guid.Parse("ad78907f-7b15-4bbd-8272-4e7b7596417b");

    public async Task ResetCheckoutSelectionsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.Investigations.ExecuteDeleteAsync();
        await database.PurchaseOrders.ExecuteDeleteAsync();
        await database.DataSelections.ExecuteDeleteAsync();
        database.DataSelections.AddRange(
            CreateSelection(
                CheckoutSelectionId,
                [
                    new Coordinate(10.0000, 56.0000),
                    new Coordinate(10.0100, 56.0000),
                    new Coordinate(10.0100, 56.0100),
                    new Coordinate(10.0000, 56.0100),
                    new Coordinate(10.0000, 56.0000)
                ]),
            CreateSelection(
                NoOfferSelectionId,
                [
                    new Coordinate(10.0400, 56.0000),
                    new Coordinate(10.0500, 56.0000),
                    new Coordinate(10.0500, 56.0100),
                    new Coordinate(10.0400, 56.0100),
                    new Coordinate(10.0400, 56.0000)
                ]));
        await database.SaveChangesAsync();
    }

    public async Task<IReadOnlyList<PurchaseOrder>> GetPurchaseOrdersAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        return await database.PurchaseOrders
            .AsNoTracking()
            .Include(order => order.Investigation)
            .OrderBy(order => order.Id)
            .ToListAsync();
    }

    private static PersistedDataSelection CreateSelection(Guid id, Coordinate[] coordinates) => new()
    {
        Id = id,
        OwnerUserId = "buyer-a",
        OrganisationId = "org-alpha",
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326)
            .CreatePolygon(coordinates)
    };
}
