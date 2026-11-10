using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Workers;

public sealed class FixtureInvestigationProcessor(
    DbContextOptions<DataSelectionDbContext> options,
    TimeProvider timeProvider,
    IFixtureOutcomeCatalog outcomeCatalog)
{
    private const string FixtureSourceMode = "fixture";

    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default)
    {
        await using var database = new DataSelectionDbContext(options);
        var queuedInvestigation = await database.Investigations
            .Where(investigation =>
                investigation.State == InvestigationState.Queued &&
                investigation.SourceMode == FixtureSourceMode)
            .OrderBy(investigation => investigation.Id)
            .FirstOrDefaultAsync(cancellationToken);

        if (queuedInvestigation is null)
        {
            return false;
        }

        queuedInvestigation.StartAcquiring(timeProvider);
        var outcome = outcomeCatalog.Find(queuedInvestigation.FixtureOutcome);

        if (outcome is { Kind: FixtureOutcomeKind.NoData, SafeMessageCode: { } safeMessageCode })
        {
            queuedInvestigation.MarkNoData(timeProvider, safeMessageCode);
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        throw new InvalidOperationException(
            $"Unsupported fixture outcome '{queuedInvestigation.FixtureOutcome ?? "missing"}'.");
    }
}
