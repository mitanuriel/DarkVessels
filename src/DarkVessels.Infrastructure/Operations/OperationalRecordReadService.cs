using DarkVessels.Domain.Access;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DarkVessels.Infrastructure.Operations;

public interface IOperationalRecordReadService
{
    Task<OperationalRecordView?> FindForOperatorAsync(
        Guid correlationId,
        RequestingUser requester,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Reads the deliberately narrow, redacted operational lifecycle projection.
/// It queries only lifecycle events; customer orders, selections, offers,
/// results, fixture outcomes, and user identities are never materialized here.
/// </summary>
public sealed class OperationalRecordReadService(DbContextOptions<DataSelectionDbContext> options)
    : IOperationalRecordReadService
{
    public async Task<OperationalRecordView?> FindForOperatorAsync(
        Guid correlationId,
        RequestingUser requester,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(correlationId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(requester);

        if (requester.Role != PlatformRole.PlatformOperator)
        {
            return null;
        }

        await using var database = new DataSelectionDbContext(options);
        var events = await database.InvestigationEvents
            .AsNoTracking()
            .Where(item => item.CorrelationId == correlationId)
            .OrderBy(item => item.Sequence)
            .Select(item => new OperationalEventView(
                item.OccurredAtUtc,
                item.State,
                item.SourceMode,
                item.FailureCategory,
                item.SafeMessageCode))
            .ToListAsync(cancellationToken);

        return events.Count == 0
            ? null
            : new OperationalRecordView(correlationId, events);
    }
}

/// <summary>
/// An operator-only correlation record. It intentionally contains no order,
/// investigation, selection, organisation, customer, offer, fixture outcome, result,
/// preview, payload, or exception identifier.
/// </summary>
public sealed record OperationalRecordView(
    Guid CorrelationId,
    IReadOnlyList<OperationalEventView> Events);

/// <summary>
/// A redacted, chronologically ordered lifecycle event for operator review.
/// </summary>
public sealed record OperationalEventView(
    DateTimeOffset OccurredAtUtc,
    InvestigationState State,
    string SourceMode,
    string? FailureCategory,
    string? SafeMessageCode);
