namespace DarkVessels.Infrastructure.Operations;

public sealed class WorkerHeartbeatPolicy
{
    public WorkerHeartbeatPolicy(string workerName, TimeSpan maximumAge)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);
        if (maximumAge <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(maximumAge), "Worker heartbeat maximum age must be positive.");
        }

        WorkerName = workerName;
        MaximumAge = maximumAge;
    }

    public string WorkerName { get; }

    public TimeSpan MaximumAge { get; }
}
