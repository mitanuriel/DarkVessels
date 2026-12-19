using System.Net;
using DarkVessels.Web.IntegrationTests.Authentication;
using Microsoft.AspNetCore.Mvc.Testing;
using DarkVessels.Web.Identity;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DarkVessels.Web.IntegrationTests;

[Collection("WebPostGIS")]
public sealed class IdentityMaintenanceTests
{
    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    [InlineData("not a connection string")]
    [InlineData("Host=127.0.0.1;Port=1;Database=unreachable;Timeout=1")]
    public async Task BadTargetReturnsNonzeroWithoutPrintingConnectionDetails(string? target)
    {
        using var errors = new StringWriter();
        Assert.NotEqual(0, await IdentityMaintenance.RunAsync(target, errors));
        Assert.Equal("Identity maintenance failed.", errors.ToString().Trim());
    }

    [Theory]
    [InlineData(" ", "org", "Buyer")]
    [InlineData("alice", " ", "Buyer")]
    [InlineData("alice", "org", "0")]
    [InlineData("alice", "org", "buyer")]
    [InlineData("alice", "org", "Buyer,PlatformOperator")]
    [InlineData("alice", " org", "Buyer")]
    public async Task InvalidProvisioningAttributesAreRejectedBeforeReadingPassword(string name, string org, string role)
    {
        using var errors = new StringWriter();
        using var input = new StringReader("untouched");
        var result = await AccountProvisioning.RunAsync("Host=127.0.0.1;Port=1", name, org, role, input, errors);
        Assert.NotEqual(0, result);
        Assert.Equal("Account provisioning failed.", errors.ToString().Trim());
        Assert.Equal("untouched", await input.ReadLineAsync());
    }

    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task IsolatedIdentitySchemaRejectsLegacyStateAndPreservesUsersOnRepeat()
    {
        var settings = new NpgsqlConnectionStringBuilder(WebPostGisTestProfile.GetRequiredConnectionString())
        {
            SearchPath = $"identity_test_{Guid.NewGuid():N}",
            Pooling = false
        };
        await using var db = new ApplicationIdentityDbContext(
            new DbContextOptionsBuilder<ApplicationIdentityDbContext>().UseNpgsql(settings.ConnectionString).Options);
        var schema = new NpgsqlCommandBuilder().QuoteIdentifier(settings.SearchPath);
        var create = "CREATE SCHEMA " + schema;
        var drop = "DROP SCHEMA " + schema + " CASCADE";
        await db.Database.ExecuteSqlRawAsync(create);
        try
        {
            await db.Database.ExecuteSqlRawAsync("CREATE TABLE legacy (id integer)");
            Assert.NotEqual(0, await IdentityMaintenance.RunAsync(settings.ConnectionString, TextWriter.Null));
            await db.Database.ExecuteSqlRawAsync("DROP TABLE legacy");
            Assert.Equal(0, await IdentityMaintenance.RunAsync(settings.ConnectionString, TextWriter.Null));
            Assert.Empty(await db.Users.ToListAsync());
            Assert.Empty(await db.Roles.ToListAsync());
            var password = $"Aa1!{Guid.NewGuid():N}";
            Task<int> Create(string role, string organisation, string secret) =>
                AccountProvisioning.RunAsync(settings.ConnectionString, "synthetic", organisation, role,
                    new StringReader(secret), TextWriter.Null);

            Assert.NotEqual(0, await Create("0", "org", password));
            Assert.NotEqual(0, await Create("Buyer", "", password));
            Assert.NotEqual(0, await Create("Buyer", "org", "short"));
            Assert.Empty(await db.Roles.ToListAsync());
            Assert.Equal(0, await Create("Buyer", "org", password));
            Assert.NotEqual(0, await Create("PlatformOperator", "other", password));
            Assert.Equal(0, await IdentityMaintenance.RunAsync(settings.ConnectionString, TextWriter.Null));
            var user = await db.Users.AsNoTracking().SingleAsync();
            Assert.Equal("org", user.OrganisationId);
            Assert.NotEqual(password, user.PasswordHash);
            Assert.Equal("Buyer", (await db.Roles.SingleAsync()).Name);
            await VerifyLoginAsync(settings.ConnectionString, password);
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE \"AspNetUsers\" DROP COLUMN \"OrganisationId\"");
            Assert.NotEqual(0, await IdentityMaintenance.RunAsync(settings.ConnectionString, TextWriter.Null));
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync(drop);
        }
    }

    private sealed class DeployedFactory(string connection) : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
            new Dictionary<string, string?>
            {
                ["Deployment:Enabled"] = "true",
                ["Deployment:TrustedProxy"] = "192.0.2.2",
                ["FixtureIdentity:SeedEnabled"] = "false",
                ["DemoRegistration:Enabled"] = "false",
                ["ConnectionStrings:Identity"] = connection,
                ["IdentityDatabase:Provider"] = "postgresql"
            };
    }

    private static async Task VerifyLoginAsync(string connection, string password)
    {
        await using var factory = new DeployedFactory(connection);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });
        var denied = await DemoRegistrationTests.SignInAsync(client, "synthetic", password + "x");
        Assert.Equal(HttpStatusCode.OK, denied.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await client.GetAsync("/selections/new")).StatusCode);
        var accepted = await DemoRegistrationTests.SignInAsync(client, "synthetic", password);
        Assert.Equal(HttpStatusCode.Redirect, accepted.StatusCode);
        Assert.Contains(accepted.Headers.GetValues("Set-Cookie"), value =>
            value.Contains("Identity.Application", StringComparison.Ordinal) &&
            value.Contains("; secure", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/selections/new")).StatusCode);
    }
}
