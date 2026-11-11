using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

[Collection("PostGIS")]
public sealed class FixtureWorkerCycleTests
{
    private const string WorkerName = "fixture-investigation-worker";
    private static readonly DateTimeOffset CycleCompletedAtUtc = new(2026, 11, 11, 21, 15, 0, TimeSpan.Zero);

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RunOnceAsync_WhenNoInvestigationIsQueued_PersistsDurableIdleCycleHeartbeat()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureDeletedAsync();
            await setupDatabase.Database.EnsureCreatedAsync();
        }

        var timeProvider = new FixedTimeProvider(CycleCompletedAtUtc);
        var heartbeatStore = new WorkerHeartbeatStore(options, timeProvider);
        var cycle = new FixtureWorkerCycle(
            new FixtureInvestigationProcessor(options, timeProvider, FixtureOutcomeCatalog.LoadEmbedded()),
            heartbeatStore,
            new WorkerExecutionPolicy(WorkerName, TimeSpan.FromSeconds(1)));

        var processedInvestigation = await cycle.RunOnceAsync();
        var persistedHeartbeat = await heartbeatStore.GetLastSuccessfulCycleAtUtcAsync(WorkerName);

        Assert.False(processedInvestigation);
        Assert.Equal(CycleCompletedAtUtc, persistedHeartbeat);
    }

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task RecordSuccessfulCycleAsync_WhenWorkerHeartbeatAlreadyExists_UpdatesTheSingleDurableRecord()
    {
        var options = DataSelectionDbContextOptions.CreateForPostgres(
            PostGisTestProfile.GetRequiredConnectionString());

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureDeletedAsync();
            await setupDatabase.Database.EnsureCreatedAsync();
        }

        var initialStore = new WorkerHeartbeatStore(options, new FixedTimeProvider(CycleCompletedAtUtc));
        await initialStore.RecordSuccessfulCycleAsync(WorkerName);

        var updatedAtUtc = CycleCompletedAtUtc.AddMinutes(1);
        var updatedStore = new WorkerHeartbeatStore(options, new FixedTimeProvider(updatedAtUtc));
        await updatedStore.RecordSuccessfulCycleAsync(WorkerName);

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var persistedHeartbeat = await verificationDatabase.WorkerHeartbeats.SingleAsync();

        Assert.Equal(WorkerName, persistedHeartbeat.WorkerName);
        Assert.Equal(updatedAtUtc, persistedHeartbeat.LastSuccessfulCycleAtUtc);
    }

    [Fact]
    public async Task RunOnceAsync_WhenProcessorFails_DoesNotRecordHeartbeat()
    {
        var heartbeatStore = new RecordingWorkerHeartbeatStore();
        var cycle = new FixtureWorkerCycle(
            new ThrowingFixtureInvestigationProcessor(),
            heartbeatStore,
            new WorkerExecutionPolicy(WorkerName, TimeSpan.FromSeconds(1)));

        await Assert.ThrowsAsync<InvalidOperationException>(() => cycle.RunOnceAsync());

        Assert.Empty(heartbeatStore.RecordedWorkerNames);
    }

    private sealed class ThrowingFixtureInvestigationProcessor : IFixtureInvestigationProcessor
    {
        public Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Controlled processor failure.");
    }

    private sealed class RecordingWorkerHeartbeatStore : IWorkerHeartbeatStore
    {
        public List<string> RecordedWorkerNames { get; } = [];

        public Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default)
        {
            RecordedWorkerNames.Add(workerName);
            return Task.CompletedTask;
        }

        public Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
            string workerName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult<DateTimeOffset?>(null);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }
}
