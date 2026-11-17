using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;
using Npgsql;

namespace DarkVessels.Web.IntegrationTests.Selections;

public static class WebPostGisTestProfile
{
    private const string ExpectedDatabaseName = "darkvessels_test";

    public static string GetRequiredConnectionString()
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable("DARKVESSELS_POSTGIS_CONNECTION");
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException(
                "Set DARKVESSELS_POSTGIS_CONNECTION after starting the explicit PostGIS test profile.");
        }

        var connectionString = new NpgsqlConnectionStringBuilder(configuredConnectionString);
        if (!string.Equals(connectionString.Database, ExpectedDatabaseName, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"PostGIS web integration tests may only use the '{ExpectedDatabaseName}' database.");
        }

        if (!string.Equals(connectionString.Host, "127.0.0.1", StringComparison.Ordinal) &&
            !string.Equals(connectionString.Host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("PostGIS web integration tests may only use a loopback database host.");
        }

        return connectionString.ConnectionString;
    }
}

public sealed class PostGisWebFactAttribute : FactAttribute
{
    public PostGisWebFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DARKVESSELS_POSTGIS_CONNECTION")))
        {
            Skip = "Set DARKVESSELS_POSTGIS_CONNECTION after starting the explicit PostGIS test profile.";
        }
    }
}

[CollectionDefinition("WebPostGIS", DisableParallelization = true)]
public sealed class WebPostGisCollectionDefinition;

public class PostGisSelectionWebFactory : Authentication.DarkVesselsWebFactory
{
    public static readonly Guid BuyerASelectionId = Guid.Parse("a3770d98-0a2b-41aa-a79d-03c4e1ef571f");
    public static readonly Guid BuyerBSelectionId = Guid.Parse("7a65e69a-a8f0-4b85-90be-dc1c5129b4dc");
    public static readonly Guid BuyerCSelectionId = Guid.Parse("a7085b3f-8b3a-42f3-90ec-791ecee0bfe2");

    protected override string DataSelectionConnectionString => WebPostGisTestProfile.GetRequiredConnectionString();

    public async Task ResetSelectionsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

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
    }

    public async Task<IReadOnlyList<PersistedDataSelection>> GetSelectionsAsync()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        return await database.DataSelections
            .AsNoTracking()
            .OrderBy(selection => selection.Id)
            .ToListAsync();
    }

    private static PersistedDataSelection CreateSelection(Guid id, string ownerUserId, string organisationId) => new()
    {
        Id = id,
        OwnerUserId = ownerUserId,
        OrganisationId = organisationId,
        SourceMode = "fixture",
        StartDate = new DateOnly(2024, 9, 9),
        EndDate = new DateOnly(2024, 10, 9),
        RequestedCollections = id == BuyerASelectionId
            ? ["sentinel-1", "sentinel-2"]
            : ["sentinel-1"],
        AreaOfInterest = new GeometryFactory(new PrecisionModel(), srid: 4326).CreatePolygon(
        [
            new Coordinate(10.0000, 56.0000),
            new Coordinate(10.0020, 56.0000),
            new Coordinate(10.0020, 56.0020),
            new Coordinate(10.0000, 56.0020),
            new Coordinate(10.0000, 56.0000)
        ])
    };
}
