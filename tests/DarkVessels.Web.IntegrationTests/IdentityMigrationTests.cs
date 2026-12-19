using DarkVessels.Web.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DarkVessels.Web.IntegrationTests;

public sealed class IdentityMigrationTests
{
    [Fact]
    public void PostgreSqlIdentityHasAnUpToDateIndependentSchema()
    {
        using var db = CreateContext();
        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public void InitialMigrationCreatesIdentityWithoutAccountsAndReversesOnlyItsTables()
    {
        using var db = CreateContext();
        var migrator = db.GetService<IMigrator>();
        const string baseline = "20261219125640_InitialIdentity";
        var up = migrator.GenerateScript(Migration.InitialDatabase, baseline);
        var down = migrator.GenerateScript(baseline, Migration.InitialDatabase);
        string[] tables = ["Users", "Roles", "RoleClaims", "UserClaims", "UserLogins", "UserRoles", "UserTokens"];
        foreach (var table in tables)
        {
            Assert.Contains($"CREATE TABLE \"AspNet{table}\"", up);
            Assert.Contains($"DROP TABLE \"AspNet{table}\"", down);
        }

        Assert.Contains("\"OrganisationId\" character varying(96) NOT NULL", up);
        Assert.Contains("\"DisplayName\" character varying(80) NOT NULL", up);
        Assert.DoesNotContain("INSERT INTO \"AspNet", up);
        Assert.DoesNotContain("DROP TABLE", up);
        Assert.DoesNotContain("data_selections", down);
    }

    private static ApplicationIdentityDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<ApplicationIdentityDbContext>()
            .UseNpgsql("Host=127.0.0.1;Port=1;Database=identity_model_test")
            .Options);
}
