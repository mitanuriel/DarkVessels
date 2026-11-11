using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Web.Operations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.IntegrationTests.Operations;

public sealed class DatabaseReadinessHealthCheckTests
{
    [Fact]
    public void CreatePolicy_WhenProbeTimeoutIsNotPositive_RejectsTheUnsafeConfiguration()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new DatabaseReadinessPolicy(TimeSpan.Zero));
    }

    [Fact]
    public async Task CheckHealthAsync_WhenDatabaseConfigurationCannotCreateAProbe_ReturnsUnhealthyWithoutPropagatingTheFailure()
    {
        var check = new DatabaseReadinessHealthCheck(
            new DbContextOptions<DataSelectionDbContext>(),
            new DatabaseReadinessPolicy(TimeSpan.FromSeconds(1)));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }
}
