using DarkVessels.Infrastructure.Workers;
using DarkVessels.Worker;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

public sealed class FixtureInvestigationWorkerTests
{
    [Fact]
    public async Task StartAsync_RunsOneCycleBeforeWaitingForItsConfiguredPollInterval()
    {
        var cycle = new SignallingFixtureWorkerCycle();
        using var worker = new FixtureInvestigationWorker(
            cycle,
            new WorkerExecutionPolicy("fixture-investigation-worker", TimeSpan.FromDays(1)),
            NullLogger<FixtureInvestigationWorker>.Instance);

        await worker.StartAsync(CancellationToken.None);
        await cycle.FirstRun.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(1, cycle.RunCount);
    }

    [Theory]
    [InlineData("database")]
    [InlineData("persistence")]
    [InlineData("processing")]
    public async Task StartAsync_WhenKnownCycleFailureOccurs_LogsOnlyTheSafeWarningAndContinuesPolling(
        string failureKind)
    {
        var cycle = new FailOnceFixtureWorkerCycle(CreateKnownFailure(failureKind));
        var logger = new RecordingLogger<FixtureInvestigationWorker>();
        using var worker = new FixtureInvestigationWorker(
            cycle,
            new WorkerExecutionPolicy("fixture-investigation-worker", TimeSpan.FromMilliseconds(10)),
            logger);

        await worker.StartAsync(CancellationToken.None);
        await cycle.SuccessfulRetry.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await worker.StopAsync(CancellationToken.None);

        var entry = Assert.Single(logger.Entries);
        Assert.Equal(LogLevel.Warning, entry.LogLevel);
        Assert.Equal("Fixture worker cycle failed; readiness will remain degraded.", entry.Message);
        Assert.Null(entry.Exception);
        Assert.True(cycle.RunCount >= 2);
    }

    [Fact]
    public async Task StopAsync_WhenCycleIsCancelledDuringWork_StopsWithoutLoggingAFailure()
    {
        var cycle = new CancellationAwareFixtureWorkerCycle();
        var logger = new RecordingLogger<FixtureInvestigationWorker>();
        using var worker = new FixtureInvestigationWorker(
            cycle,
            new WorkerExecutionPolicy("fixture-investigation-worker", TimeSpan.FromDays(1)),
            logger);

        await worker.StartAsync(CancellationToken.None);
        await cycle.Started.Task.WaitAsync(TimeSpan.FromSeconds(2));
        await worker.StopAsync(CancellationToken.None);

        Assert.Equal(1, cycle.RunCount);
        Assert.Empty(logger.Entries);
    }

    private static Exception CreateKnownFailure(string failureKind) => failureKind switch
    {
        "database" => new NpgsqlException("Controlled database failure."),
        "persistence" => new DbUpdateException("Controlled persistence failure."),
        "processing" => new InvalidOperationException("Controlled processing failure."),
        _ => throw new ArgumentOutOfRangeException(nameof(failureKind))
    };

    private sealed class SignallingFixtureWorkerCycle : IFixtureWorkerCycle
    {
        private int _runCount;

        public TaskCompletionSource FirstRun { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RunCount => _runCount;

        public Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _runCount);
            FirstRun.TrySetResult();
            return Task.FromResult(false);
        }
    }

    private sealed class FailOnceFixtureWorkerCycle(Exception failure) : IFixtureWorkerCycle
    {
        private int _runCount;

        public TaskCompletionSource SuccessfulRetry { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RunCount => _runCount;

        public Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _runCount) == 1)
            {
                throw failure;
            }

            SuccessfulRetry.TrySetResult();
            return Task.FromResult(false);
        }
    }

    private sealed class CancellationAwareFixtureWorkerCycle : IFixtureWorkerCycle
    {
        private int _runCount;

        public TaskCompletionSource Started { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public int RunCount => _runCount;

        public async Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
        {
            Interlocked.Increment(ref _runCount);
            Started.TrySetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return false;
        }
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<LogEntry> Entries { get; } = [];

        public IDisposable? BeginScope<TState>(TState _)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId _,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Entries.Add(new LogEntry(logLevel, formatter(state, exception), exception));
        }
    }

    private sealed record LogEntry(LogLevel LogLevel, string Message, Exception? Exception);
}
