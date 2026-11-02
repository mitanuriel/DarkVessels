using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests.Persistence;

public sealed class DataSelectionPersistenceTests
{
    private static readonly Guid KnownFixtureSelectionId = Guid.Parse("644bbf73-446f-4eb2-b2c5-f5cb1b4a9bfc");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task SaveAsync_WhenKnownFixtureAoiIsPersisted_ReloadsSpatialAndOwnershipData()
    {
        var connectionString = PostGisTestDatabase.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var expected = new PersistedDataSelection
        {
            Id = KnownFixtureSelectionId,
            OwnerUserId = "buyer-a",
            OrganisationId = "org-alpha",
            StartDate = new DateOnly(2024, 9, 9),
            EndDate = new DateOnly(2024, 10, 9),
            RequestedCollection = "sentinel-1",
            AreaOfInterest = CreateKnownFixtureAoi()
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
        Assert.Equal(new DateOnly(2024, 9, 9), reloaded.StartDate);
        Assert.Equal(new DateOnly(2024, 10, 9), reloaded.EndDate);
        Assert.Equal("sentinel-1", reloaded.RequestedCollection);
        Assert.Equal(4326, reloaded.AreaOfInterest.SRID);
        Assert.Equal(10d, reloaded.AreaOfInterest.Coordinate.X);
        Assert.Equal(56d, reloaded.AreaOfInterest.Coordinate.Y);
        Assert.True(expected.AreaOfInterest.EqualsTopologically(reloaded.AreaOfInterest));
    }

    private static Polygon CreateKnownFixtureAoi()
    {
        var geometryFactory = new GeometryFactory(new PrecisionModel(), srid: 4326);

        return geometryFactory.CreatePolygon(
        [
            new Coordinate(10.0000, 56.0000),
            new Coordinate(10.0100, 56.0000),
            new Coordinate(10.0100, 56.0100),
            new Coordinate(10.0000, 56.0100),
            new Coordinate(10.0000, 56.0000)
        ]);
    }

    private static class PostGisTestDatabase
    {
        private const string ConnectionStringEnvironmentVariable = "DARKVESSELS_POSTGIS_CONNECTION";
        private const string ExpectedDatabaseName = "darkvessels_test";

        public static string GetRequiredConnectionString()
        {
            var configuredConnectionString = Environment.GetEnvironmentVariable(ConnectionStringEnvironmentVariable);
            if (string.IsNullOrWhiteSpace(configuredConnectionString))
            {
                throw new InvalidOperationException(
                    $"Set {ConnectionStringEnvironmentVariable} after starting the explicit PostGIS test profile.");
            }

            var connectionString = new NpgsqlConnectionStringBuilder(configuredConnectionString);
            if (!string.Equals(connectionString.Database, ExpectedDatabaseName, StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    $"PostGIS integration tests may only use the '{ExpectedDatabaseName}' database.");
            }

            if (!string.Equals(connectionString.Host, "127.0.0.1", StringComparison.Ordinal) &&
                !string.Equals(connectionString.Host, "localhost", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("PostGIS integration tests may only use a loopback database host.");
            }

            return connectionString.ConnectionString;
        }
    }
}

public sealed class PostGisFactAttribute : FactAttribute
{
    public PostGisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DARKVESSELS_POSTGIS_CONNECTION")))
        {
            Skip = "Set DARKVESSELS_POSTGIS_CONNECTION after starting the explicit PostGIS test profile.";
        }
    }
}
