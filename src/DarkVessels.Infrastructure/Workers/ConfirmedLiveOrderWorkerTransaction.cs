using System.Data;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Infrastructure.Workers;

/// <summary>
/// Claims and fulfils one confirmed live order from persisted state.
/// It is deliberately unregistered: fixture processing remains the only
/// application-composed worker path until preview compensation, retention,
/// poison-work handling, and live policy composition are decided separately.
/// </summary>
public interface IConfirmedLiveOrderWorkerTransaction
{
    Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default);
}

public sealed class ConfirmedLiveOrderWorkerTransaction(
    DbContextOptions<DataSelectionDbContext> options,
    ProviderTerminalOutcomeProcessor outcomeProcessor,
    TimeProvider timeProvider,
    IProviderPreviewStore previewStore,
    ILogger<ConfirmedLiveOrderWorkerTransaction> logger) : IConfirmedLiveOrderWorkerTransaction
{
    private const string LiveSourceMode = "live";

    public async Task<bool> ProcessOneAsync(CancellationToken cancellationToken = default)
    {
        var purchaseOrderId = await ClaimOneAsync(cancellationToken);
        if (purchaseOrderId is null)
        {
            return false;
        }

        return await FulfilClaimedOrderAsync(purchaseOrderId.Value, cancellationToken);
    }

    private async Task<Guid?> ClaimOneAsync(CancellationToken cancellationToken)
    {
        await using var database = new DataSelectionDbContext(options);
        await using var transaction = await database.Database.BeginTransactionAsync(
            IsolationLevel.ReadCommitted,
            cancellationToken);
        var now = timeProvider.GetUtcNow();

        var candidates = await database.Investigations
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM investigations
                WHERE "State" = {(int)InvestigationState.Queued}
                  AND "SourceMode" = {LiveSourceMode}
                  AND ("NextAttemptAtUtc" IS NULL OR "NextAttemptAtUtc" <= {now})
                ORDER BY "Id"
                FOR UPDATE SKIP LOCKED
                LIMIT 1
                """)
            .ToListAsync(cancellationToken);
        var investigation = candidates.SingleOrDefault();
        if (investigation is null)
        {
            return null;
        }

        await database.Entry(investigation)
            .Collection(item => item.Events)
            .LoadAsync(cancellationToken);

        investigation.StartAcquiring(timeProvider);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return investigation.PurchaseOrderId;
    }

    private async Task<bool> FulfilClaimedOrderAsync(
        Guid purchaseOrderId,
        CancellationToken cancellationToken)
    {
        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .Include(item => item.Investigation)
            .ThenInclude(item => item.Events)
            .SingleOrDefaultAsync(item => item.Id == purchaseOrderId, cancellationToken)
            ?? throw new InvalidOperationException("A claimed investigation must have a purchase order.");
        var selection = await database.DataSelections
            .SingleOrDefaultAsync(item => item.Id == order.SelectionId, cancellationToken)
            ?? throw new InvalidOperationException("A claimed purchase order must have a data selection.");

        if (order.Investigation.State != InvestigationState.Acquiring)
        {
            return false;
        }

        var outcomeApplied = await outcomeProcessor.ProcessAsync(order, selection, cancellationToken);
        if (!outcomeApplied)
        {
            return false;
        }

        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await CompensateUnpersistedPreviewAsync(
                order.Investigation.Result?.PreviewReference);
            throw;
        }

        return true;
    }

    private async Task CompensateUnpersistedPreviewAsync(string? previewReference)
    {
        if (string.IsNullOrWhiteSpace(previewReference))
        {
            return;
        }

        try
        {
            await previewStore.DeleteAsync(previewReference, CancellationToken.None);
        }
        catch (Exception)
        {
            // Compensation must not mask the persistence fault or disclose preview references.
            logger.LogWarning("A live preview compensation attempt did not complete.");
        }
    }
}
