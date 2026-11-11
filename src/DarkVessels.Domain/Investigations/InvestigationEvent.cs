namespace DarkVessels.Domain.Investigations;

/// <summary>
/// An immutable, redacted lifecycle record. It deliberately excludes customer,
/// order, selection, offer, fixture outcome/details, result, preview, payload, and exception
/// details; those must never enter the operator projection by accident.
/// </summary>
public sealed class InvestigationEvent
{
    private InvestigationEvent()
    {
    }

    private InvestigationEvent(
        Guid investigationId,
        int sequence,
        Guid correlationId,
        DateTimeOffset occurredAtUtc,
        InvestigationState state,
        string sourceMode,
        string? failureCategory,
        string? safeMessageCode)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(investigationId, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfNegative(sequence);
        ArgumentOutOfRangeException.ThrowIfEqual(correlationId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);

        if (occurredAtUtc.Offset != TimeSpan.Zero)
        {
            throw new ArgumentException("Operational event timestamps must be UTC.", nameof(occurredAtUtc));
        }

        InvestigationId = investigationId;
        Sequence = sequence;
        CorrelationId = correlationId;
        OccurredAtUtc = occurredAtUtc;
        State = state;
        SourceMode = sourceMode;
        FailureCategory = failureCategory;
        SafeMessageCode = safeMessageCode;
    }

    /// <summary>
    /// Persistence-only foreign key. It is never part of an operator view.
    /// </summary>
    public Guid InvestigationId { get; private set; }

    public int Sequence { get; private set; }

    public Guid CorrelationId { get; private set; }

    public DateTimeOffset OccurredAtUtc { get; private set; }

    public InvestigationState State { get; private set; }

    public string SourceMode { get; private set; } = string.Empty;

    public string? FailureCategory { get; private set; }

    public string? SafeMessageCode { get; private set; }

    internal static InvestigationEvent Create(
        Guid investigationId,
        int sequence,
        Guid correlationId,
        DateTimeOffset occurredAtUtc,
        InvestigationState state,
        string sourceMode,
        string? failureCategory,
        string? safeMessageCode) => new(
        investigationId,
        sequence,
        correlationId,
        occurredAtUtc,
        state,
        sourceMode,
        failureCategory,
        safeMessageCode);
}
