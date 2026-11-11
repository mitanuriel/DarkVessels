using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Workers;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.Operations;

public sealed class WorkerHeartbeatHealthCheck(
    IWorkerHeartbeatStore heartbeatStore,
    WorkerHeartbeatPolicy policy,
    DatabaseReadinessPolicy databaseReadinessPolicy,
    TimeProvider timeProvider) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(databaseReadinessPolicy.ProbeTimeout);

        DateTimeOffset? lastSuccessfulCycleAtUtc;
        try
        {
            lastSuccessfulCycleAtUtc = await heartbeatStore.GetLastSuccessfulCycleAtUtcAsync(
                policy.WorkerName,
                timeout.Token);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy();
        }
        // The heartbeat itself is a database dependency. Keep its failure
        // closed so the health framework cannot log a raw provider failure.
        catch (Exception) when (!cancellationToken.IsCancellationRequested)
        {
            return HealthCheckResult.Unhealthy();
        }

        var utcNow = timeProvider.GetUtcNow();

        if (lastSuccessfulCycleAtUtc is null ||
            lastSuccessfulCycleAtUtc > utcNow ||
            utcNow - lastSuccessfulCycleAtUtc > policy.MaximumAge)
        {
            return HealthCheckResult.Degraded();
        }

        return HealthCheckResult.Healthy();
    }
}
