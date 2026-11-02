using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests;

public static class PostGisTestProfile
{
    public const string ConnectionStringEnvironmentVariable = "DARKVESSELS_POSTGIS_CONNECTION";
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

public sealed class PostGisFactAttribute : FactAttribute
{
    public PostGisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(PostGisTestProfile.ConnectionStringEnvironmentVariable)))
        {
            Skip = $"Set {PostGisTestProfile.ConnectionStringEnvironmentVariable} after starting the explicit PostGIS test profile.";
        }
    }
}

[CollectionDefinition("PostGIS", DisableParallelization = true)]
public sealed class PostGisCollectionDefinition;
