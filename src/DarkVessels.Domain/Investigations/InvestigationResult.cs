namespace DarkVessels.Domain.Investigations;

/// <summary>
/// The safe, persisted result metadata for one successful investigation.
/// The source provenance is captured from the order's immutable selected-offer
/// snapshot; it is not inferred from a provider outcome descriptor.
/// </summary>
public sealed class InvestigationResult
{
    private const string FixtureSourceMode = "fixture";
    private const string LiveSourceMode = "live";
    private const string LiveResultIdPrefix = "cdse-preview-";
    private const string LivePreviewReferencePrefix = "preview://v1/";
    private const string LivePreviewReferenceSuffix = ".png";
    private const int LiveOpaqueTokenLength = 64;
    private const int MaximumLiveSourceIdentifierLength = 256;

    public const string SafeOpticalProcessingSummary =
        "Rendered Sentinel-2 L2A true-colour preview. No vessel-detection analysis was performed.";

    public const string SafeLiveProcessingSummary =
        "Rendered Sentinel-1 GRD preview. No vessel-detection analysis was performed.";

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
        string? markerSetId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(resultId);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceIdentifier);
        ArgumentException.ThrowIfNullOrWhiteSpace(previewReference);
        ArgumentException.ThrowIfNullOrWhiteSpace(processingSummary);

        if (!string.Equals(sourceMode, FixtureSourceMode, StringComparison.Ordinal) &&
            !string.Equals(sourceMode, LiveSourceMode, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The result source mode must be fixture or live.",
                nameof(sourceMode));
        }

        if (string.Equals(sourceMode, FixtureSourceMode, StringComparison.Ordinal) &&
            string.IsNullOrWhiteSpace(markerSetId))
        {
            throw new ArgumentException(
                "A fixture result requires a marker-set identifier.",
                nameof(markerSetId));
        }

        if (string.Equals(sourceMode, LiveSourceMode, StringComparison.Ordinal) &&
            markerSetId is not null)
        {
            throw new ArgumentException(
                "A live result cannot carry a fixture marker-set identifier.",
                nameof(markerSetId));
        }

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

    public string? MarkerSetId { get; private set; }

    public static InvestigationResult Create(
        string resultId,
        string sourceMode,
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        string previewReference,
        string processingSummary,
        string? markerSetId)
    {
        if (!string.Equals(sourceMode, FixtureSourceMode, StringComparison.Ordinal))
        {
            throw new ArgumentException(
                "The general result factory supports fixture results only.",
                nameof(sourceMode));
        }

        return new(
            resultId,
            sourceMode,
            sourceIdentifier,
            acquiredAtUtc,
            previewReference,
            processingSummary,
            markerSetId);
    }

    /// <summary>
    /// Creates safe persisted metadata for a live Sentinel preview. Provider
    /// output cannot supply a path, URI, free-text summary, or fixture marker
    /// through this boundary.
    /// </summary>
    public static InvestigationResult CreateLive(
        string resultId,
        string sourceIdentifier,
        DateTimeOffset acquiredAtUtc,
        string previewReference,
        bool optical = false)
    {
        if (!IsOpaqueValue(resultId, LiveResultIdPrefix, suffix: string.Empty))
        {
            throw new ArgumentException(
                "A live result identifier must use the approved opaque format.",
                nameof(resultId));
        }

        if (!IsSafeLiveSourceIdentifier(sourceIdentifier))
        {
            throw new ArgumentException(
                "A live source identifier contains unsupported characters or exceeds the limit.",
                nameof(sourceIdentifier));
        }

        if (!IsOpaqueValue(
                previewReference,
                LivePreviewReferencePrefix,
                LivePreviewReferenceSuffix))
        {
            throw new ArgumentException(
                "A live preview reference must use the approved opaque format.",
                nameof(previewReference));
        }

        return new(
            resultId,
            LiveSourceMode,
            sourceIdentifier,
            acquiredAtUtc,
            previewReference,
            optical ? SafeOpticalProcessingSummary : SafeLiveProcessingSummary,
            markerSetId: null);
    }

    private static bool IsOpaqueValue(string? value, string prefix, string suffix)
    {
        if (value is null ||
            value.Length != prefix.Length + LiveOpaqueTokenLength + suffix.Length ||
            !value.StartsWith(prefix, StringComparison.Ordinal) ||
            !value.EndsWith(suffix, StringComparison.Ordinal))
        {
            return false;
        }

        var token = value.AsSpan(prefix.Length, LiveOpaqueTokenLength);
        foreach (var character in token)
        {
            if (!char.IsAsciiDigit(character) && character is not (>= 'a' and <= 'f'))
            {
                return false;
            }
        }

        return true;
    }

    private static bool IsSafeLiveSourceIdentifier(string? sourceIdentifier) =>
        !string.IsNullOrWhiteSpace(sourceIdentifier) &&
        sourceIdentifier.Length <= MaximumLiveSourceIdentifierLength &&
        sourceIdentifier.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '-' or '.');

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
