using System.Data.Common;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Worker;

/// <summary>
/// Recurring host for the unregistered temporary-preview retention cycle. It
/// is intentionally not added to the current fixture Worker composition.
/// </summary>
public sealed class PreviewTemporaryFileRetentionWorker(
    IPreviewTemporaryFileRetentionCycle cycle,
    PreviewTemporaryFileRetentionPolicy policy,
    ILogger<PreviewTemporaryFileRetentionWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(policy.SweepInterval);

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
            catch (IOException)
            {
                LogCycleFailure();
            }
            catch (UnauthorizedAccessException)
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
        logger.LogWarning("Preview temporary-file retention cycle failed; successful previews remain unchanged.");
}
