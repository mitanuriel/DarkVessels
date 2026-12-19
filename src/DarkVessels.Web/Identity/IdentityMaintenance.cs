using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.Identity;

public static class IdentityMaintenance
{
    public static async Task<int> RunAsync(string? connection, TextWriter errors)
    {
        try
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(connection);
            await using var db = new ApplicationIdentityDbContext(
                new DbContextOptionsBuilder<ApplicationIdentityDbContext>().UseNpgsql(connection).Options);
            // Require an existing database. Migration must never silently create a mistyped target.
            await db.Database.OpenConnectionAsync();
            var columns = await db.Database.SqlQueryRaw<string>("""
                SELECT table_name || '.' || column_name AS "Value"
                FROM information_schema.columns WHERE table_schema = current_schema()
                """).ToListAsync();
            if (columns.Count == 0)
            {
                await db.Database.MigrateAsync();
            }
            else
            {
                // A legacy EnsureCreated database has no trusted migration history.
                // New versions must explicitly support upgrading the current baseline.
                var expected = db.Model.GetRelationalModel().Tables
                    .SelectMany(table => table.Columns.Select(column => $"{table.Name}.{column.Name}"))
                    .Append("__EFMigrationsHistory.MigrationId")
                    .Append("__EFMigrationsHistory.ProductVersion");
                if (!columns.ToHashSet(StringComparer.Ordinal).SetEquals(expected) ||
                    !(await db.Database.GetAppliedMigrationsAsync()).SequenceEqual(db.Database.GetMigrations()))
                {
                    throw new InvalidOperationException("Unrecognized Identity schema.");
                }
            }

            return 0;
        }
        catch (Exception)
        {
            await errors.WriteLineAsync("Identity maintenance failed.");
            return 1;
        }
    }
}
