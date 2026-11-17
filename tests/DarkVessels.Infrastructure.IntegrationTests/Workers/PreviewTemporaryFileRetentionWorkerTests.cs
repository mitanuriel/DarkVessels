using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Workers;
using DarkVessels.Worker;
using Microsoft.Extensions.Logging.Abstractions;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

public sealed class PreviewTemporaryFileRetentionWorkerTests
{
    [Fact]
    public async Task StartAsync_RunsOneRetentionCycleBeforeWaitingForItsConfiguredSweepInterval()
    {
        var cycle = new SignallingRetentionCycle();
        using var worker = new PreviewTemporaryFileRetentionWorker(
            cycle,
            new PreviewTemporaryFileRetentionPolicy(
                temporaryFileMaximumAge: TimeSpan.FromHours(24),
                sweepInterval: TimeSpan.FromDays(1)),
            NullLogger<PreviewTemporaryFileRetentionWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await cycle.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(1, cycle.RunCount);
    }

    private sealed class SignallingRetentionCycle : IPreviewTemporaryFileRetentionCycle
    {
        public TaskCompletionSource FirstRun { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RunCount { get; private set; }

        public Task<PreviewTemporaryFileCleanupAudit> RunOnceAsync(
            CancellationToken cancellationToken = default)
        {
            RunCount++;
            FirstRun.TrySetResult();
            return Task.FromResult<PreviewTemporaryFileCleanupAudit>(null!);
        }
    }
}
