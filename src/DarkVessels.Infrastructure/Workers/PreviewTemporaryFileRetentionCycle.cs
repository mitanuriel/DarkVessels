using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace DarkVessels.Infrastructure.Workers;

public interface IPreviewTemporaryFileRetentionCycle
{
    Task<PreviewTemporaryFileCleanupAudit> RunOnceAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Unregistered retention cycle for private preview staging files. Every
/// completed or partially failed sweep receives an operational audit record;
/// it does not inspect or mutate investigations, results, or final previews.
/// </summary>
public sealed class PreviewTemporaryFileRetentionCycle(
    DbContextOptions<DataSelectionDbContext> databaseOptions,
    IProviderPreviewStore previewStore,
    PreviewTemporaryFileRetentionPolicy policy,
    TimeProvider timeProvider,
    ILogger<PreviewTemporaryFileRetentionCycle> logger) : IPreviewTemporaryFileRetentionCycle
{
    public async Task<PreviewTemporaryFileCleanupAudit> RunOnceAsync(
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(databaseOptions);
        ArgumentNullException.ThrowIfNull(previewStore);
        ArgumentNullException.ThrowIfNull(policy);
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(logger);

        cancellationToken.ThrowIfCancellationRequested();
        var recordedAtUtc = timeProvider.GetUtcNow();
        var staleBeforeUtc = recordedAtUtc.Subtract(policy.TemporaryFileMaximumAge);
        PreviewTemporaryFileCleanupResult cleanup;
        try
        {
            cleanup = await previewStore.CleanupTemporaryFilesAsync(
                staleBeforeUtc,
                cancellationToken);
        }
        catch (IOException)
        {
            cleanup = new PreviewTemporaryFileCleanupResult(0, 0, 1);
        }
        catch (UnauthorizedAccessException)
        {
            cleanup = new PreviewTemporaryFileCleanupResult(0, 0, 1);
        }

        var audit = PreviewTemporaryFileCleanupAudit.Create(
            recordedAtUtc,
            staleBeforeUtc,
            cleanup);
        await using var database = new DataSelectionDbContext(databaseOptions);
        database.PreviewTemporaryFileCleanupAudits.Add(audit);
        await database.SaveChangesAsync(cancellationToken);

        if (audit.FailedFileCount == 0)
        {
            logger.LogInformation(
                "Preview temporary-file retention completed with {DeletedFileCount} deleted files.",
                audit.DeletedFileCount);
        }
        else
        {
            logger.LogWarning(
                "Preview temporary-file retention recorded {FailedFileCount} cleanup failures.",
                audit.FailedFileCount);
        }

        return audit;
    }
}
