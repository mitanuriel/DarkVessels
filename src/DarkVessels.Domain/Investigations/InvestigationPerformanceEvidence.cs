using System.Runtime.CompilerServices;

namespace DarkVessels.Domain.Investigations;

/// <summary>
/// The measurements captured when an investigation reaches a terminal state.
/// Omitted properties are explicitly unavailable rather than zero.
/// </summary>
public sealed class InvestigationPerformanceEvidenceInput
{
    public TimeSpan? CatalogueQueryDuration { get; init; }

    public TimeSpan? AcquisitionDuration { get; init; }

    public TimeSpan? ProcessingDuration { get; init; }

    public TimeSpan? TotalJobDuration { get; init; }

    public TimeSpan? QueueAge { get; init; }

    public int? RetryCount { get; init; }

    public int? ProductCount { get; init; }

    public long? TransferredOrProducedByteCount { get; init; }

    public int? MaximumPreviewWidthPixels { get; init; }

    public int? MaximumPreviewHeightPixels { get; init; }

    public long? MaximumPreviewBytes { get; init; }

    public TimeSpan? AcquisitionTimeout { get; init; }
}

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

    private InvestigationPerformanceEvidence(InvestigationPerformanceEvidenceInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        EnsureNonNegative(input.CatalogueQueryDuration);
        EnsureNonNegative(input.AcquisitionDuration);
        EnsureNonNegative(input.ProcessingDuration);
        EnsureNonNegative(input.TotalJobDuration);
        EnsureNonNegative(input.QueueAge);
        EnsureNonNegative(input.RetryCount, "Retry count cannot be negative when measured.");
        EnsureNonNegative(input.ProductCount, "Product count cannot be negative when measured.");
        EnsureNonNegative(input.TransferredOrProducedByteCount, "Byte count cannot be negative when measured.");

        var hasAnyAcquisitionBound = input.MaximumPreviewWidthPixels is not null ||
            input.MaximumPreviewHeightPixels is not null ||
            input.MaximumPreviewBytes is not null ||
            input.AcquisitionTimeout is not null;
        var hasAllAcquisitionBounds = input.MaximumPreviewWidthPixels is not null &&
            input.MaximumPreviewHeightPixels is not null &&
            input.MaximumPreviewBytes is not null &&
            input.AcquisitionTimeout is not null;
        if (hasAnyAcquisitionBound && !hasAllAcquisitionBounds)
        {
            throw new ArgumentException(
                "Acquisition bounds must be recorded together or all reported as unavailable.");
        }

        if (hasAllAcquisitionBounds)
        {
            EnsurePositive(input.MaximumPreviewWidthPixels!.Value);
            EnsurePositive(input.MaximumPreviewHeightPixels!.Value);
            EnsurePositive(input.MaximumPreviewBytes!.Value);
            EnsurePositive(input.AcquisitionTimeout!.Value);
        }

        CatalogueQueryDuration = input.CatalogueQueryDuration;
        AcquisitionDuration = input.AcquisitionDuration;
        ProcessingDuration = input.ProcessingDuration;
        TotalJobDuration = input.TotalJobDuration;
        QueueAge = input.QueueAge;
        RetryCount = input.RetryCount;
        ProductCount = input.ProductCount;
        TransferredOrProducedByteCount = input.TransferredOrProducedByteCount;
        MaximumPreviewWidthPixels = input.MaximumPreviewWidthPixels;
        MaximumPreviewHeightPixels = input.MaximumPreviewHeightPixels;
        MaximumPreviewBytes = input.MaximumPreviewBytes;
        AcquisitionTimeout = input.AcquisitionTimeout;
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

    public static InvestigationPerformanceEvidence Create() => new(new InvestigationPerformanceEvidenceInput());

    public static InvestigationPerformanceEvidence Create(InvestigationPerformanceEvidenceInput input) => new(input);

    internal void AttachToInvestigation(Guid investigationId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(investigationId, Guid.Empty);

        if (InvestigationId != Guid.Empty)
        {
            throw new InvalidOperationException("Performance evidence is already linked to an investigation.");
        }

        InvestigationId = investigationId;
    }

    private static void EnsureNonNegative(
        TimeSpan? value,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value.HasValue && value.Value < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), "A measured duration cannot be negative.");
        }
    }

    private static void EnsureNonNegative(
        int? value,
        string message,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), message);
        }
    }

    private static void EnsureNonNegative(
        long? value,
        string message,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value is < 0)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), message);
        }
    }

    private static void EnsurePositive(
        int value,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), "A configured acquisition bound must be positive.");
        }
    }

    private static void EnsurePositive(
        long value,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value <= 0)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), "A configured acquisition bound must be positive.");
        }
    }

    private static void EnsurePositive(
        TimeSpan value,
        [CallerArgumentExpression("value")] string? expression = null)
    {
        if (value <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(GetParameterName(expression), "A configured timeout must be positive.");
        }
    }

    private static string? GetParameterName(string? expression)
    {
        var propertyName = expression?.Split('.').LastOrDefault();
        return string.IsNullOrEmpty(propertyName)
            ? propertyName
            : char.ToLowerInvariant(propertyName[0]) + propertyName[1..];
    }
}
