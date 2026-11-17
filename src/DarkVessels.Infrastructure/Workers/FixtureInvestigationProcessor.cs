using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Workers;

public interface IFixtureInvestigationProcessor
{
    Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default);
}

public sealed class FixtureInvestigationProcessor(
    DbContextOptions<DataSelectionDbContext> options,
    TimeProvider timeProvider,
    IFixtureOutcomeCatalog outcomeCatalog) : IFixtureInvestigationProcessor
{
    private const string FixtureSourceMode = "fixture";

    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default)
    {
        await using var database = new DataSelectionDbContext(options);
        var queuedInvestigation = await database.Investigations
            .Include(investigation => investigation.Events)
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
            queuedInvestigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create());
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        if (outcome is
            {
                Kind: FixtureOutcomeKind.Failed,
                FailureCategory: { } failureCategory,
                SafeMessageCode: { } failureSafeMessageCode
            })
        {
            queuedInvestigation.MarkFailed(timeProvider, failureCategory, failureSafeMessageCode);
            queuedInvestigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create());
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        if (outcome is { Kind: FixtureOutcomeKind.Succeeded, SuccessResult: { } successResult })
        {
            var purchaseOrder = await database.PurchaseOrders
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    order => order.Id == queuedInvestigation.PurchaseOrderId,
                    cancellationToken);
            if (purchaseOrder is null)
            {
                throw new InvalidOperationException(
                    $"Queued investigation '{queuedInvestigation.Id}' has no linked purchase order.");
            }

            var selectedOffer = purchaseOrder.SelectedOffer;
            queuedInvestigation.StartProcessing(timeProvider);
            queuedInvestigation.CompleteSucceeded(
                timeProvider,
                InvestigationResult.Create(
                    resultId: successResult.ResultId,
                    sourceMode: selectedOffer.SourceMode,
                    sourceIdentifier: selectedOffer.SourceIdentifier,
                    acquiredAtUtc: selectedOffer.AcquiredAtUtc,
                    previewReference: successResult.PreviewReference,
                    processingSummary: successResult.ProcessingSummary,
                    markerSetId: successResult.MarkerSetId));
            queuedInvestigation.RecordPerformanceEvidence(InvestigationPerformanceEvidence.Create());
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }

        throw new InvalidOperationException(
            $"Unsupported fixture outcome '{queuedInvestigation.FixtureOutcome ?? "missing"}'.");
    }
}
