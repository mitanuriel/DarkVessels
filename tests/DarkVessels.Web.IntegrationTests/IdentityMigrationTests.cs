using DarkVessels.Web.Identity;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.IntegrationTests;

public sealed class IdentityMigrationTests
{
    [Fact]
    public void PostgreSqlIdentityHasAnUpToDateIndependentSchema()
    {
        using var db = new ApplicationIdentityDbContext(
            new DbContextOptionsBuilder<ApplicationIdentityDbContext>()
                .UseNpgsql("Host=localhost;Database=identity_model_test")
                .Options);
        Assert.NotEmpty(db.Database.GetMigrations());
        Assert.False(db.Database.HasPendingModelChanges());
    }
}
