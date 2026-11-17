using DarkVessels.Domain.Access;
using DarkVessels.Domain.Checkout;
using DarkVessels.Domain.Investigations;
using DarkVessels.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace DarkVessels.Infrastructure.Reviews;

public interface IOperationalReviewService
{
    /// <summary>
    /// Records one immutable operational-usability check against a terminal
    /// order visible to the requesting maritime analyst. Invisible and
    /// non-terminal records deliberately share one unavailable outcome.
    /// </summary>
    Task<OperationalReviewRecordingResult> RecordAsync(
        Guid orderId,
        RequestingUser requester,
        OperationalReviewStatus status,
        CancellationToken cancellationToken = default);
}

public enum OperationalReviewRecordingResult
{
    Recorded,
    AlreadyRecorded,
    Unavailable
}

/// <summary>
/// The write boundary for a maritime analyst's operational usability check.
/// It accepts no caller-supplied owner, organisation, reviewer, timestamp, or
/// source result; all such values are either loaded from the visible order or
/// derived from trusted server state.
/// </summary>
public sealed class OperationalReviewService(
    DbContextOptions<DataSelectionDbContext> options,
    TimeProvider timeProvider) : IOperationalReviewService
{
    public async Task<OperationalReviewRecordingResult> RecordAsync(
        Guid orderId,
        RequestingUser requester,
        OperationalReviewStatus status,
        CancellationToken cancellationToken = default)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(orderId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(requester);

        if (requester.Role != PlatformRole.MaritimeAnalyst ||
            !OperationalReviewStatusValues.IsDefined(status))
        {
            return OperationalReviewRecordingResult.Unavailable;
        }

        await using var database = new DataSelectionDbContext(options);
        var order = await database.PurchaseOrders
            .Include(candidate => candidate.Investigation)
            .Include(candidate => candidate.OperationalReview)
            .SingleOrDefaultAsync(candidate =>
                candidate.Id == orderId &&
                candidate.OrganisationId == requester.OrganisationId,
                cancellationToken);
        if (order is null || !IsTerminal(order.Investigation.State))
        {
            return OperationalReviewRecordingResult.Unavailable;
        }

        if (order.OperationalReview is not null)
        {
            return OperationalReviewRecordingResult.AlreadyRecorded;
        }

        order.RecordOperationalReview(OperationalReview.Record(
            requester.UserId,
            timeProvider.GetUtcNow(),
            status));

        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return OperationalReviewRecordingResult.Recorded;
        }
        catch (DbUpdateException exception) when (IsReviewUniqueViolation(exception))
        {
            // A concurrent same-order submission may have won after the
            // initial read. The first review stays immutable.
            return OperationalReviewRecordingResult.AlreadyRecorded;
        }
    }

    private static bool IsTerminal(InvestigationState state) =>
        state is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed;

    private static bool IsReviewUniqueViolation(DbUpdateException exception) =>
        exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation
        };
}
