using Microsoft.EntityFrameworkCore.Design;

namespace DarkVessels.Infrastructure.Persistence;

/// <summary>
/// Creates only the operational context used by explicit migration tooling.
/// The placeholder connection is intentionally unusable and context creation
/// does not contact a database.
/// </summary>
public sealed class DataSelectionDesignTimeDbContextFactory :
    IDesignTimeDbContextFactory<DataSelectionDbContext>
{
    private const string DesignTimeConnectionString =
        "Host=127.0.0.1;Port=1;Database=darkvessels_migrations_design_only;Username=not_used;Password=not_used;Timeout=1";

    public DataSelectionDbContext CreateDbContext(string[] args) =>
        new(DataSelectionDbContextOptions.CreateForPostgres(DesignTimeConnectionString));
}
