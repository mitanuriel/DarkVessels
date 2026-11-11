using System.Data.Common;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Worker;

public sealed class FixtureInvestigationWorker(
    IFixtureWorkerCycle cycle,
    WorkerExecutionPolicy policy,
    ILogger<FixtureInvestigationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(policy.PollInterval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await cycle.RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (DbException)
            {
                LogCycleFailure();
            }
            catch (DbUpdateException)
            {
                LogCycleFailure();
            }
            catch (InvalidOperationException)
            {
                LogCycleFailure();
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private void LogCycleFailure() =>
        logger.LogWarning("Fixture worker cycle failed; readiness will remain degraded.");
}
