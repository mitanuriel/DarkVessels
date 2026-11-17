namespace DarkVessels.Domain.Investigations;

/// <summary>
/// A durable, explicitly nullable measurement record for one terminal
/// investigation. A null metric means that this workflow did not collect the
/// measurement; it must never be interpreted as zero or estimated by a
/// consumer.
/// </summary>
public sealed class InvestigationPerformanceEvidence
{
    private InvestigationPerformanceEvidence()
    {
    }

    private InvestigationPerformanceEvidence(
        TimeSpan? catalogueQueryDuration,
        TimeSpan? acquisitionDuration,
        TimeSpan? processingDuration,
        TimeSpan? totalJobDuration,
        TimeSpan? queueAge,
        int? retryCount,
        int? productCount,
        long? transferredOrProducedByteCount,
        int? maximumPreviewWidthPixels,
        int? maximumPreviewHeightPixels,
        long? maximumPreviewBytes,
        TimeSpan? acquisitionTimeout)
    {
        EnsureNonNegative(catalogueQueryDuration, nameof(catalogueQueryDuration));
        EnsureNonNegative(acquisitionDuration, nameof(acquisitionDuration));
        EnsureNonNegative(processingDuration, nameof(processingDuration));
        EnsureNonNegative(totalJobDuration, nameof(totalJobDuration));
        EnsureNonNegative(queueAge, nameof(queueAge));

        if (retryCount is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(retryCount),
                "Retry count cannot be negative when measured.");
        }

        if (productCount is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(productCount),
                "Product count cannot be negative when measured.");
        }

        if (transferredOrProducedByteCount is < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(transferredOrProducedByteCount),
                "Byte count cannot be negative when measured.");
        }

        var hasAnyAcquisitionBound = maximumPreviewWidthPixels is not null ||
            maximumPreviewHeightPixels is not null ||
            maximumPreviewBytes is not null ||
            acquisitionTimeout is not null;
        var hasAllAcquisitionBounds = maximumPreviewWidthPixels is not null &&
            maximumPreviewHeightPixels is not null &&
            maximumPreviewBytes is not null &&
            acquisitionTimeout is not null;
        if (hasAnyAcquisitionBound && !hasAllAcquisitionBounds)
        {
            throw new ArgumentException(
                "Acquisition bounds must be recorded together or all reported as unavailable.");
        }

        if (hasAllAcquisitionBounds)
        {
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
                maximumPreviewWidthPixels!.Value,
                nameof(maximumPreviewWidthPixels));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
                maximumPreviewHeightPixels!.Value,
                nameof(maximumPreviewHeightPixels));
            ArgumentOutOfRangeException.ThrowIfNegativeOrZero(
                maximumPreviewBytes!.Value,
                nameof(maximumPreviewBytes));
            EnsurePositive(acquisitionTimeout!.Value, nameof(acquisitionTimeout));
        }

        CatalogueQueryDuration = catalogueQueryDuration;
        AcquisitionDuration = acquisitionDuration;
        ProcessingDuration = processingDuration;
        TotalJobDuration = totalJobDuration;
        QueueAge = queueAge;
        RetryCount = retryCount;
        ProductCount = productCount;
        TransferredOrProducedByteCount = transferredOrProducedByteCount;
        MaximumPreviewWidthPixels = maximumPreviewWidthPixels;
        MaximumPreviewHeightPixels = maximumPreviewHeightPixels;
        MaximumPreviewBytes = maximumPreviewBytes;
        AcquisitionTimeout = acquisitionTimeout;
    }

    public Guid InvestigationId { get; private set; }

    public TimeSpan? CatalogueQueryDuration { get; private set; }

    public TimeSpan? AcquisitionDuration { get; private set; }

    public TimeSpan? ProcessingDuration { get; private set; }

    public TimeSpan? TotalJobDuration { get; private set; }

    /// <summary>
    /// The observed interval between the persisted queued event and the
    /// durable acquiring claim. It is unavailable when the source lifecycle
    /// history cannot establish both points safely.
    /// </summary>
    public TimeSpan? QueueAge { get; private set; }

    /// <summary>
    /// The observed number of automatic retries performed by this workflow.
    /// It remains unavailable for historical records that were not
    /// instrumented; current no-retry workers record zero explicitly.
    /// </summary>
    public int? RetryCount { get; private set; }

    public int? ProductCount { get; private set; }

    public long? TransferredOrProducedByteCount { get; private set; }

    public int? MaximumPreviewWidthPixels { get; private set; }

    public int? MaximumPreviewHeightPixels { get; private set; }

    public long? MaximumPreviewBytes { get; private set; }

    public TimeSpan? AcquisitionTimeout { get; private set; }

    public static InvestigationPerformanceEvidence Create(
        TimeSpan? catalogueQueryDuration = null,
        TimeSpan? acquisitionDuration = null,
        TimeSpan? processingDuration = null,
        TimeSpan? totalJobDuration = null,
        TimeSpan? queueAge = null,
        int? retryCount = null,
        int? productCount = null,
        long? transferredOrProducedByteCount = null,
        int? maximumPreviewWidthPixels = null,
        int? maximumPreviewHeightPixels = null,
        long? maximumPreviewBytes = null,
        TimeSpan? acquisitionTimeout = null) => new(
            catalogueQueryDuration,
            acquisitionDuration,
            processingDuration,
            totalJobDuration,
            queueAge,
            retryCount,
            productCount,
            transferredOrProducedByteCount,
            maximumPreviewWidthPixels,
            maximumPreviewHeightPixels,
            maximumPreviewBytes,
            acquisitionTimeout);

    internal void AttachToInvestigation(Guid investigationId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(investigationId, Guid.Empty);

        if (InvestigationId != Guid.Empty)
        {
            throw new InvalidOperationException("Performance evidence is already linked to an investigation.");
        }

        InvestigationId = investigationId;
    }

    private static void EnsureNonNegative(TimeSpan? value, string parameterName)
    {
        if (value.HasValue && value.Value < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(parameterName, "A measured duration cannot be negative.");
        }
    }

    private static void EnsurePositive(TimeSpan value, string parameterName)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(parameterName, "A configured timeout must be positive.");
        }
    }
}
