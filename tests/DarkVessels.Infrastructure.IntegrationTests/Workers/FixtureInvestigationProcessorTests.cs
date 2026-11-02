using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.IntegrationTests;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Workers;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

[Collection("PostGIS")]
public sealed class FixtureInvestigationProcessorTests
{
    private static readonly Guid InvestigationId = Guid.Parse("b4e13f66-24f0-4dc4-bdcf-42db967a1126");

    [PostGisFact]
    [Trait("Category", "PostGIS")]
    public async Task ProcessOneAsync_WhenQueuedNoDataFixtureJobExists_PersistsTerminalOutcomeAndIgnoresRepeatDelivery()
    {
        var connectionString = PostGisTestProfile.GetRequiredConnectionString();
        var options = DataSelectionDbContextOptions.CreateForPostgres(connectionString);
        var acquiringAtUtc = new DateTimeOffset(2026, 11, 2, 13, 0, 0, TimeSpan.Zero);
        var terminalAtUtc = acquiringAtUtc.AddSeconds(3);

        await using (var setupDatabase = new DataSelectionDbContext(options))
        {
            await setupDatabase.Database.EnsureCreatedAsync();

            var existing = await setupDatabase.Investigations
                .SingleOrDefaultAsync(investigation => investigation.Id == InvestigationId);

            if (existing is not null)
            {
                setupDatabase.Investigations.Remove(existing);
                await setupDatabase.SaveChangesAsync();
            }

            setupDatabase.Investigations.Add(Investigation.CreateQueued(
                id: InvestigationId,
                sourceMode: "fixture",
                fixtureOutcome: "no_data"));
            await setupDatabase.SaveChangesAsync();
        }

        var processor = new FixtureInvestigationProcessor(
            options,
            new SequenceTimeProvider(acquiringAtUtc, terminalAtUtc));

        var firstDeliveryProcessed = await processor.ProcessOneAsync();
        var repeatedDeliveryProcessed = await processor.ProcessOneAsync();

        await using var verificationDatabase = new DataSelectionDbContext(options);
        var reloaded = await verificationDatabase.Investigations
            .SingleAsync(investigation => investigation.Id == InvestigationId);

        Assert.True(firstDeliveryProcessed);
        Assert.False(repeatedDeliveryProcessed);
        Assert.Equal(InvestigationState.NoData, reloaded.State);
        Assert.Equal("fixture", reloaded.SourceMode);
        Assert.Equal("no_data", reloaded.FixtureOutcome);
        Assert.Equal("no_matching_renderable_result", reloaded.SafeMessageCode);
        Assert.Equal(acquiringAtUtc, reloaded.AcquiringAtUtc);
        Assert.Equal(terminalAtUtc, reloaded.TerminalAtUtc);
    }

    private sealed class SequenceTimeProvider(params DateTimeOffset[] utcTimes) : TimeProvider
    {
        private readonly Queue<DateTimeOffset> _remainingUtcTimes = new(utcTimes);

        public override DateTimeOffset GetUtcNow() => _remainingUtcTimes.Dequeue();
    }
}
