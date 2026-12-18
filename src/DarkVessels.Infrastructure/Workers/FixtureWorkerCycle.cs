namespace DarkVessels.Infrastructure.Workers;

public interface IFixtureWorkerCycle
{
    Task<bool> RunOnceAsync(CancellationToken cancellationToken = default);
}

public sealed class FixtureWorkerCycle(
    IFixtureInvestigationProcessor processor,
    IWorkerHeartbeatStore heartbeatStore,
    WorkerExecutionPolicy policy) : IFixtureWorkerCycle
{
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var processedInvestigation = await processor.ProcessOneAsync(cancellationToken);
        await heartbeatStore.RecordSuccessfulCycleAsync(policy.WorkerName, cancellationToken);
        return processedInvestigation;
    }
}

public sealed class WorkerExecutionPolicy
{
    public WorkerExecutionPolicy(string workerName, TimeSpan pollInterval)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);
        if (pollInterval <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(pollInterval), "Worker polling interval must be positive.");
        }

        WorkerName = workerName;
        PollInterval = pollInterval;
    }

    public string WorkerName { get; }

    public TimeSpan PollInterval { get; }
}

public sealed class LiveWorkerCycle(
    IConfirmedLiveOrderWorkerTransaction transaction,
    IWorkerHeartbeatStore heartbeatStore,
    WorkerExecutionPolicy policy) : IFixtureWorkerCycle
{
    public async Task<bool> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        var processed = await transaction.ProcessOneAsync(cancellationToken);
        await heartbeatStore.RecordSuccessfulCycleAsync(policy.WorkerName, cancellationToken);
        return processed;
    }
}
