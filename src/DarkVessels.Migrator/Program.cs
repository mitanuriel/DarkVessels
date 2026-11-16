using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace DarkVessels.Migrator;

public static class Program
{
    public static Task<int> Main(string[] args) =>
        OperationalMigrationCommand.RunAsync(args);
}

public static class OperationalMigrationCommand
{
    private const string AdoptLegacyBaselineArgument = "--adopt-legacy-baseline";

    public static async Task<int> RunAsync(
        string[] args,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);

        if (args.Any(argument => !string.Equals(
                argument,
                AdoptLegacyBaselineArgument,
                StringComparison.Ordinal)))
        {
            await Console.Error.WriteLineAsync("Unsupported migration argument.");
            return 2;
        }

        // Maintenance switches are parsed above and are not forwarded into the
        // generic configuration parser, which accepts only key/value options.
        var builder = Host.CreateApplicationBuilder([]);
        var connectionString = builder.Configuration.GetConnectionString("DarkVessels");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            await Console.Error.WriteLineAsync(
                "Operational database configuration is incomplete.");
            return 2;
        }

        await using var database = new DataSelectionDbContext(
            DataSelectionDbContextOptions.CreateForPostgres(connectionString));

        try
        {
            if (args.Contains(AdoptLegacyBaselineArgument, StringComparer.Ordinal))
            {
                var adoption = await new OperationalSchemaBaselineAdopter(database)
                    .AdoptAsync(cancellationToken);
                await Console.Out.WriteLineAsync(
                    adoption == OperationalSchemaBaselineAdoptionStatus.Adopted
                        ? "Operational baseline adopted."
                        : "Operational baseline already adopted.");
            }

            await database.Database.MigrateAsync(cancellationToken);
            await Console.Out.WriteLineAsync("Operational database migration completed.");
            return 0;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            await Console.Error.WriteLineAsync("Operational database migration was cancelled.");
            return 1;
        }
        catch
        {
            // The maintenance boundary emits no exception text because provider and
            // connection failures can contain deployment-specific details.
            await Console.Error.WriteLineAsync("Operational database migration failed.");
            return 1;
        }
    }
}
