using DarkVessels.Domain.Selections;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.IntegrationTests.Selections;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

[Collection("PostGIS")]
public sealed class DataSelectionPersistenceTests
{
    private static readonly Guid KnownFixtureSelectionId = Guid.Parse("644bbf73-446f-4eb2-b2c5-f5cb1b4a9bfc");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task SaveAsync_WhenKnownFixtureDataIsPersisted_ReloadsSpatialOwnershipAndCollectionData()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var requestedCollections = SpatialFixtureLoader.LoadRequestedCollections("selection-valid-both");
        var polygon = SpatialFixtureLoader.LoadStructuralPolygon("selection-valid-both");
        var expected = new PersistedDataSelection
        {
            Id = KnownFixtureSelectionId,
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            SourceMode = "fixture",
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollections = requestedCollections.Values.ToArray(),
            AreaOfInterest = CreateFixtureAoi(polygon)
        };

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();

        var existing = await database.DataSelections.SingleOrDefaultAsync(selection => selection.Id == expected.Id);
        if (existing is not null)
        {
            database.DataSelections.Remove(existing);
            await database.SaveChangesAsync();
        }

        database.DataSelections.Add(expected);
        await database.SaveChangesAsync();
        database.ChangeTracker.Clear();

        var reloaded = await database.DataSelections.SingleAsync(selection => selection.Id == expected.Id);

        Assert.Equal("buyer-a", reloaded.OwnerUserId);
        Assert.Equal("org-alpha", reloaded.OrganisationId);
        Assert.Equal("fixture", reloaded.SourceMode);
        Assert.Equal(new DateOnly(2024, 9, 9), reloaded.StartDate);
        Assert.Equal(new DateOnly(2024, 10, 9), reloaded.EndDate);
        Assert.Equal(["sentinel-1", "sentinel-2"], reloaded.RequestedCollections);
        Assert.Equal(4326, reloaded.AreaOfInterest.SRID);
        Assert.Equal(polygon.Positions[0].Longitude, reloaded.AreaOfInterest.Coordinate.X);
        Assert.Equal(polygon.Positions[0].Latitude, reloaded.AreaOfInterest.Coordinate.Y);
        Assert.True(expected.AreaOfInterest.EqualsTopologically(reloaded.AreaOfInterest));
    }

    private static Polygon CreateFixtureAoi(Wgs84PolygonInput polygon)
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);

        return geometryFactory.CreatePolygon(
            polygon.Positions
                .Select(position => new Coordinate(position.Longitude, position.Latitude))
                .ToArray());
    }
}
