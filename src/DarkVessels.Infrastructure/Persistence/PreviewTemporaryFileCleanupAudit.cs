using DarkVessels.Infrastructure.Providers;

namespace DarkVessels.Infrastructure.Persistence;

/// <summary>
/// One safe, path-free record of a temporary preview staging-file sweep. It
/// is intentionally independent from investigations and results, so cleanup
/// cannot change a successful acquisition into a failed one.
/// </summary>
public sealed class PreviewTemporaryFileCleanupAudit
{
    private const string CompletedOutcome = "completed";
    private const string CleanupFailedOutcome = "cleanup_failed";

    private PreviewTemporaryFileCleanupAudit()
    {
    }

    private PreviewTemporaryFileCleanupAudit(
        Guid id,
        DateTimeOffset recordedAtUtc,
        DateTimeOffset staleBeforeUtc,
        PreviewTemporaryFileCleanupResult cleanup)
    {
        Id = id;
        RecordedAtUtc = recordedAtUtc;
        StaleBeforeUtc = staleBeforeUtc;
        EligibleFileCount = cleanup.EligibleFileCount;
        DeletedFileCount = cleanup.DeletedFileCount;
        FailedFileCount = cleanup.FailedFileCount;
        OutcomeCode = cleanup.FailedFileCount == 0
            ? CompletedOutcome
            : CleanupFailedOutcome;
    }

    public Guid Id { get; private set; }

    public DateTimeOffset RecordedAtUtc { get; private set; }

    public DateTimeOffset StaleBeforeUtc { get; private set; }

    public int EligibleFileCount { get; private set; }

    public int DeletedFileCount { get; private set; }

    public int FailedFileCount { get; private set; }

    public string OutcomeCode { get; private set; } = string.Empty;

    public static PreviewTemporaryFileCleanupAudit Create(
        DateTimeOffset recordedAtUtc,
        DateTimeOffset staleBeforeUtc,
        PreviewTemporaryFileCleanupResult cleanup)
    {
        ArgumentNullException.ThrowIfNull(cleanup);
        if (cleanup.EligibleFileCount < 0 ||
            cleanup.DeletedFileCount < 0 ||
            cleanup.FailedFileCount < 0 ||
            cleanup.DeletedFileCount > cleanup.EligibleFileCount)
        {
            throw new ArgumentOutOfRangeException(
                nameof(cleanup),
                "Temporary-file cleanup counts must be non-negative and internally consistent.");
        }

        return new PreviewTemporaryFileCleanupAudit(
            Guid.NewGuid(),
            recordedAtUtc,
            staleBeforeUtc,
            cleanup);
    }
}
