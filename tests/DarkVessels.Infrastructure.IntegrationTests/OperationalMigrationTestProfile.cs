using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests;

public static class OperationalMigrationTestProfile
{
    public const string ConnectionStringEnvironmentVariable =
        "DARKVESSELS_MIGRATION_POSTGIS_CONNECTION";
    private const string ExpectedDatabaseName = "darkvessels_migration_test";
    private const int ExpectedDatabasePort = 54349;

    public static string GetRequiredConnectionString()
    {
        var configuredConnectionString = Environment.GetEnvironmentVariable(
            ConnectionStringEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            throw new InvalidOperationException(
                $"Set {ConnectionStringEnvironmentVariable} only for the isolated migration-test database.");
        }

        return ValidateConnectionString(configuredConnectionString);
    }

    internal static string ValidateConnectionString(string configuredConnectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(configuredConnectionString);
        var connectionString = new NpgsqlConnectionStringBuilder(configuredConnectionString);
        if (!string.Equals(
                connectionString.Database,
                ExpectedDatabaseName,
                StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Operational migration tests may only use the '{ExpectedDatabaseName}' database.");
        }

        if (!string.Equals(connectionString.Host, "127.0.0.1", StringComparison.Ordinal) &&
            !string.Equals(connectionString.Host, "localhost", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                "Operational migration tests may only use a loopback database host.");
        }

        if (connectionString.Port != ExpectedDatabasePort)
        {
            throw new InvalidOperationException(
                $"Operational migration tests may only use the dedicated loopback port " +
                $"{ExpectedDatabasePort}.");
        }

        return connectionString.ConnectionString;
    }
}

public sealed class OperationalMigrationPostGisFactAttribute : FactAttribute
{
    public OperationalMigrationPostGisFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(
                OperationalMigrationTestProfile.ConnectionStringEnvironmentVariable)))
        {
            Skip =
                $"Set {OperationalMigrationTestProfile.ConnectionStringEnvironmentVariable} " +
                "only for the isolated migration-test database.";
        }
    }
}
