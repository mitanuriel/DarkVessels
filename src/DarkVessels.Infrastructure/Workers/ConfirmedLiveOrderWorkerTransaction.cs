using System.Data;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using Microsoft.EntityFrameworkCore;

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
    TimeProvider timeProvider) : IConfirmedLiveOrderWorkerTransaction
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

        var candidates = await database.Investigations
            .FromSqlInterpolated(
                $"""
                SELECT *
                FROM investigations
                WHERE "State" = {(int)InvestigationState.Queued}
                  AND "SourceMode" = {LiveSourceMode}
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

        await database.SaveChangesAsync(cancellationToken);
        return true;
    }
}
