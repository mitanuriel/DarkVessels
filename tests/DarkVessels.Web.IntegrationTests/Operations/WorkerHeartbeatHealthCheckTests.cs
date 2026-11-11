using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Workers;
using DarkVessels.Web.Operations;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace DarkVessels.Web.IntegrationTests.Operations;

public sealed class WorkerHeartbeatHealthCheckTests
{
    private static readonly DateTimeOffset ReferenceTime = new(2026, 11, 11, 21, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan MaximumHeartbeatAge = TimeSpan.FromSeconds(30);
    private const string WorkerName = "fixture-investigation-worker";

    [Fact]
    public async Task CheckHealthAsync_WhenHeartbeatIsWithinConfiguredAge_ReturnsHealthy()
    {
        var result = await CreateCheck(ReferenceTime.AddSeconds(-30)).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Healthy, result.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenHeartbeatIsMissing_ReturnsDegraded()
    {
        var result = await CreateCheck(null).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Degraded, result.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenHeartbeatIsStaleOrFuture_ReturnsDegraded()
    {
        var stale = await CreateCheck(ReferenceTime.AddSeconds(-31)).CheckHealthAsync(new HealthCheckContext());
        var future = await CreateCheck(ReferenceTime.AddSeconds(1)).CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Degraded, stale.Status);
        Assert.Equal(HealthStatus.Degraded, future.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenHeartbeatStoreIsUnavailable_ReturnsUnhealthyWithoutPropagatingTheFailure()
    {
        var check = new WorkerHeartbeatHealthCheck(
            new UnavailableWorkerHeartbeatStore(),
            new WorkerHeartbeatPolicy(WorkerName, MaximumHeartbeatAge),
            new DatabaseReadinessPolicy(TimeSpan.FromSeconds(1)),
            new FixedTimeProvider(ReferenceTime));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    [Fact]
    public async Task CheckHealthAsync_WhenHeartbeatStoreCancelsItsOwnProbe_ReturnsUnhealthy()
    {
        var check = new WorkerHeartbeatHealthCheck(
            new CancellingWorkerHeartbeatStore(),
            new WorkerHeartbeatPolicy(WorkerName, MaximumHeartbeatAge),
            new DatabaseReadinessPolicy(TimeSpan.FromSeconds(1)),
            new FixedTimeProvider(ReferenceTime));

        var result = await check.CheckHealthAsync(new HealthCheckContext());

        Assert.Equal(HealthStatus.Unhealthy, result.Status);
    }

    private static WorkerHeartbeatHealthCheck CreateCheck(DateTimeOffset? lastSuccessfulCycleAtUtc) => new(
        new StubWorkerHeartbeatStore(lastSuccessfulCycleAtUtc),
        new WorkerHeartbeatPolicy(WorkerName, MaximumHeartbeatAge),
        new DatabaseReadinessPolicy(TimeSpan.FromSeconds(1)),
        new FixedTimeProvider(ReferenceTime));

    private sealed class StubWorkerHeartbeatStore(DateTimeOffset? lastSuccessfulCycleAtUtc) : IWorkerHeartbeatStore
    {
        public Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
            string workerName,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(lastSuccessfulCycleAtUtc);
    }

    private sealed class FixedTimeProvider(DateTimeOffset utcNow) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => utcNow;
    }

    private sealed class UnavailableWorkerHeartbeatStore : IWorkerHeartbeatStore
    {
        public Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
            string workerName,
            CancellationToken cancellationToken = default) =>
            throw new InvalidOperationException("Controlled heartbeat-store failure.");
    }

    private sealed class CancellingWorkerHeartbeatStore : IWorkerHeartbeatStore
    {
        public Task RecordSuccessfulCycleAsync(string workerName, CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public Task<DateTimeOffset?> GetLastSuccessfulCycleAtUtcAsync(
            string workerName,
            CancellationToken cancellationToken = default) =>
            Task.FromCanceled<DateTimeOffset?>(new CancellationToken(canceled: true));
    }
}
