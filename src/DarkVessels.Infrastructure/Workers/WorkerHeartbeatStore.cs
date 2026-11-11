using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Workers;

public interface IWorkerHeartbeatStore
{
    Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default);

    Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
        string workerName,
        CancellationToken cancellationToken = default);
}

public sealed class WorkerHeartbeatStore(
    DbContextOptions<DataSelectionDbContext> options,
    TimeProvider timeProvider) : IWorkerHeartbeatStore
{
    public async Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);

        await using var database = new DataSelectionDbContext(options);
        var heartbeat = await database.WorkerHeartbeats
            .SingleOrDefaultAsync(item => item.WorkerName == workerName, cancellationToken);

        if (heartbeat is null)
        {
            database.WorkerHeartbeats.Add(new WorkerHeartbeat
            {
                WorkerName = workerName,
                LastSuccessfulCycleAtUtc = timeProvider.GetUtcNow()
            });
        }
        else
        {
            heartbeat.LastSuccessfulCycleAtUtc = timeProvider.GetUtcNow();
        }

        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
        string workerName,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerName);

        await using var database = new DataSelectionDbContext(options);
        return await database.WorkerHeartbeats
            .AsNoTracking()
            .Where(item => item.WorkerName == workerName)
            .Select(item => (DateTimeOffset?)item.LastSuccessfulCycleAtUtc)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
