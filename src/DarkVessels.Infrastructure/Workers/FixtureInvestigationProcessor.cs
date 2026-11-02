using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Workers;

public sealed class FixtureInvestigationProcessor(
    DbContextOptions<DataSelectionDbContext> options,
    TimeProvider timeProvider)
{
    private const string FixtureSourceMode = "fixture";
    private const string NoDataOutcome = "no_data";
    private const string NoDataSafeMessageCode = "no_matching_renderable_result";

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

        if (queuedInvestigation.FixtureOutcome == NoDataOutcome)
        {
            queuedInvestigation.MarkNoData(timeProvider, NoDataSafeMessageCode);
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        throw new InvalidOperationException(
            $"Unsupported fixture outcome '{queuedInvestigation.FixtureOutcome ?? "missing"}'.");
    }
}
