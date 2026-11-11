namespace DarkVessels.Domain.Investigations;

/// <summary>
/// The safe, persisted result metadata for one successful investigation.
/// The source provenance is captured from the order's immutable selected-offer
/// snapshot; it is not inferred from a provider outcome descriptor.
/// </summary>
public sealed class InvestigationResult
{
    private InvestigationResult()
    {
    }

    private InvestigationResult(
        string resultId,
        string sourceMode,
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        string previewReference,
        string processingSummary,
        string markerSetId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resultId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(previewReference);
        ArgumentException.ThrowIfNullOrWhiteSpace(processingSummary);
        ArgumentException.ThrowIfNullOrWhiteSpace(markerSetId);

        if (acquiredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("The result acquisition time must be UTC.", nameof(acquiredAtUtc));
        }

        ResultId = resultId;
        SourceMode = sourceMode;
        SourceIdentifier = sourceIdentifier;
        AcquiredAtUtc = acquiredAtUtc;
        PreviewReference = previewReference;
        ProcessingSummary = processingSummary;
        MarkerSetId = markerSetId;
    }

    /// <summary>
    /// Also the primary key: one result can belong to only one investigation.
    /// </summary>
    public Guid InvestigationId { get; private set; }

    /// <summary>
    /// An opaque source/provider result identifier. It is deliberately not
    /// globally unique because one deterministic fixture descriptor can serve
    /// more than one simulated order.
    /// </summary>
    public string ResultId { get; private set; } = string.Empty;

    public string SourceMode { get; private set; } = string.Empty;

    public string SourceIdentifier { get; private set; } = string.Empty;

    public DateTimeOffset AcquiredAtUtc { get; private set; }

    public string PreviewReference { get; private set; } = string.Empty;

    public string ProcessingSummary { get; private set; } = string.Empty;

    public string MarkerSetId { get; private set; } = string.Empty;

    public static InvestigationResult Create(
        string resultId,
        string sourceMode,
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        string previewReference,
        string processingSummary,
        string markerSetId) => new(
            resultId,
            sourceMode,
            sourceIdentifier,
            acquiredAtUtc,
            previewReference,
            processingSummary,
            markerSetId);

    internal void AttachToInvestigation(Guid investigationId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(investigationId, Guid.Empty);

        if (InvestigationId != Guid.Empty)
        {
            throw new InvalidOperationException("A result is already linked to an investigation.");
        }

        InvestigationId = investigationId;
    }
}
