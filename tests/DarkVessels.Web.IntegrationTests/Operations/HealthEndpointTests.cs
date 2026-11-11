using System.Net;
using System.Text.Json;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.IntegrationTests.Authentication;
using DarkVessels.Web.IntegrationTests.Selections;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Web.IntegrationTests.Operations;

public sealed class HealthEndpointTests
{
    [Fact]
    public async Task GetHealthEndpoints_WhenDataDependenciesAreUnavailable_ReportsLiveProcessSeparatelyFromReadiness()
    {
        using var factory = new DarkVesselsWebFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        var liveResponse = await client.GetAsync("/health/live");
        var liveBody = await liveResponse.Content.ReadAsStringAsync();
        var readyResponse = await client.GetAsync("/health/ready");
        var readyBody = await readyResponse.Content.ReadAsStringAsync();
        using var liveJson = JsonDocument.Parse(liveBody);
        using var readyJson = JsonDocument.Parse(readyBody);

        Assert.Equal(HttpStatusCode.OK, liveResponse.StatusCode);
        Assert.Equal(HttpStatusCode.ServiceUnavailable, readyResponse.StatusCode);
        Assert.Equal("healthy", liveJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("not_ready", readyJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("unhealthy", readyJson.RootElement.GetProperty("components").GetProperty("database").GetString());
        Assert.Equal("unhealthy", readyJson.RootElement.GetProperty("components").GetProperty("worker").GetString());
        Assert.False(readyBody.Contains("127.0.0.1", StringComparison.OrdinalIgnoreCase));
        Assert.False(readyBody.Contains("ConnectionStrings", StringComparison.OrdinalIgnoreCase));
        Assert.False(readyBody.Contains("not_used", StringComparison.OrdinalIgnoreCase));
    }
}

[Collection("WebPostGIS")]
public sealed class HealthEndpointPostGisTests
{
    [PostGisWebFact]
    [Trait("Category", "PostGIS")]
    public async Task GetReady_WhenDatabaseAndWorkerHeartbeatAreHealthy_ReturnsReadyThenDegradesForStaleWorker()
    {
        using var factory = new HealthPostGisWebFactory();
        await HealthPostGisWebFactory.SetWorkerHeartbeatAsync(DateTimeOffset.UtcNow);
        using var client = factory.CreateClient();

        var liveResponse = await client.GetAsync("/health/live");
        var readyResponse = await client.GetAsync("/health/ready");
        var readyBody = await readyResponse.Content.ReadAsStringAsync();
        using var readyJson = JsonDocument.Parse(readyBody);

        Assert.Equal(HttpStatusCode.OK, liveResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, readyResponse.StatusCode);
        Assert.Equal("healthy", readyJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("healthy", readyJson.RootElement.GetProperty("components").GetProperty("database").GetString());
        Assert.Equal("healthy", readyJson.RootElement.GetProperty("components").GetProperty("worker").GetString());

        await HealthPostGisWebFactory.SetWorkerHeartbeatAsync(null);

        var missingReadyResponse = await client.GetAsync("/health/ready");
        var missingReadyBody = await missingReadyResponse.Content.ReadAsStringAsync();
        using var missingReadyJson = JsonDocument.Parse(missingReadyBody);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, missingReadyResponse.StatusCode);
        Assert.Equal("not_ready", missingReadyJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("healthy", missingReadyJson.RootElement.GetProperty("components").GetProperty("database").GetString());
        Assert.Equal("degraded", missingReadyJson.RootElement.GetProperty("components").GetProperty("worker").GetString());

        await HealthPostGisWebFactory.SetWorkerHeartbeatAsync(DateTimeOffset.UtcNow.AddMinutes(-2));

        var staleReadyResponse = await client.GetAsync("/health/ready");
        var staleReadyBody = await staleReadyResponse.Content.ReadAsStringAsync();
        using var staleReadyJson = JsonDocument.Parse(staleReadyBody);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, staleReadyResponse.StatusCode);
        Assert.Equal("not_ready", staleReadyJson.RootElement.GetProperty("status").GetString());
        Assert.Equal("healthy", staleReadyJson.RootElement.GetProperty("components").GetProperty("database").GetString());
        Assert.Equal("degraded", staleReadyJson.RootElement.GetProperty("components").GetProperty("worker").GetString());
        Assert.False(staleReadyBody.Contains("ConnectionStrings", StringComparison.OrdinalIgnoreCase));
        Assert.False(staleReadyBody.Contains("Password", StringComparison.OrdinalIgnoreCase));
    }
}

public sealed class HealthPostGisWebFactory : PostGisSelectionWebFactory
{
    private const string WorkerName = "fixture-investigation-worker";

    public static async Task SetWorkerHeartbeatAsync(DateTimeOffset? lastSuccessfulCycleAtUtc)
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            WebPostGisTestProfile.GetRequiredConnectionString());

        await using var database = new DataSelectionDbContext(options);
        await database.Database.EnsureCreatedAsync();
        await database.WorkerHeartbeats.ExecuteDeleteAsync();

        if (lastSuccessfulCycleAtUtc is not null)
        {
            database.WorkerHeartbeats.Add(new WorkerHeartbeat
            {
                WorkerName = WorkerName,
                LastSuccessfulCycleAtUtc = lastSuccessfulCycleAtUtc.Value
            });
            await database.SaveChangesAsync();
        }
    }
}
