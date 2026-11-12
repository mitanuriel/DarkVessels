using System.Data;
using Microsoft.Data.Sqlite;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public class DarkVesselsWebFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _identityConnection = new(new SqliteConnectionStringBuilder
    {
        DataSource = $"darkvessels-web-{Guid.NewGuid():N}",
        Mode = SqliteOpenMode.Memory,
        Cache = SqliteCacheMode.Shared
    }.ToString());

    public string FixturePassword { get; } = $"Fixture-{Guid.NewGuid():N}-Aa1!";

    protected virtual string DataSelectionConnectionString =>
        "Host=127.0.0.1;Port=1;Database=darkvessels_unconfigured;Username=not_used";

    protected virtual IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration => [];

    protected override IHost CreateHost(IHostBuilder builder)
    {
        if (_identityConnection.State != ConnectionState.Open)
        {
            _identityConnection.Open();
        }

        builder.ConfigureHostConfiguration(configuration =>
        {
            configuration.AddInMemoryCollection(
            [
                new KeyValuePair<string, string?>("ConnectionStrings:Identity", _identityConnection.ConnectionString),
                new KeyValuePair<string, string?>("ConnectionStrings:DarkVessels", DataSelectionConnectionString),
                new KeyValuePair<string, string?>("IdentityDatabase:Provider", "sqlite"),
                new KeyValuePair<string, string?>("FixtureIdentity:SeedEnabled", "true"),
                new KeyValuePair<string, string?>("FixtureIdentity:SeedPassword", FixturePassword),
                new KeyValuePair<string, string?>("DemoRegistration:Enabled", "true"),
                new KeyValuePair<string, string?>("SelectionValidation:MaximumInclusiveDays", "31"),
                new KeyValuePair<string, string?>("SelectionValidation:AllowedCollections:0", "sentinel-1"),
                new KeyValuePair<string, string?>("SelectionValidation:AllowedCollections:1", "sentinel-2"),
                new KeyValuePair<string, string?>("RequestBounds:MaxAoiAreaKm2", "25"),
                new KeyValuePair<string, string?>("SourcePolicy:Mode", "Fixture"),
                new KeyValuePair<string, string?>("SourcePolicy:LiveEnabled", "false"),
                new KeyValuePair<string, string?>("Worker:Name", "fixture-investigation-worker"),
                new KeyValuePair<string, string?>("Readiness:WorkerHeartbeatMaximumAgeSeconds", "60"),
                new KeyValuePair<string, string?>("Readiness:DatabaseProbeTimeoutSeconds", "1")
            ]);
            configuration.AddInMemoryCollection(AdditionalConfiguration);
        });

        return base.CreateHost(builder);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _identityConnection.Dispose();
        }
    }
}
