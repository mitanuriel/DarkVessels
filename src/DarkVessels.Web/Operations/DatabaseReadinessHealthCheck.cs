using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.Operations;

public sealed class DatabaseReadinessHealthCheck(
    DbContextOptions<DataSelectionDbContext> options,
    DatabaseReadinessPolicy policy) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(policy.ProbeTimeout);

        try
        {
            await using var database = new DataSelectionDbContext(options);
            var canConnect = await database.Database.CanConnectAsync(timeout.Token);
            return canConnect ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy();
        }
        // This closed health boundary must not give the framework an exception
        // to log or expose. A caller cancellation still propagates normally.
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy();
        }
    }
}

public sealed class DatabaseReadinessPolicy
{
    public DatabaseReadinessPolicy(TimeSpan probeTimeout)
    {
        if (probeTimeout <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(probeTimeout), "Database probe timeout must be positive.");
        }

        ProbeTimeout = probeTimeout;
    }

    public TimeSpan ProbeTimeout { get; }
}
