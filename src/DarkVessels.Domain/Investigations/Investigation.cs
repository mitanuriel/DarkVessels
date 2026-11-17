namespace DarkVessels.Domain.Investigations;

public sealed class Investigation
{
    private readonly List<InvestigationEvent> _events = [];

    private Investigation()
    {
        State = InvestigationState.Queued;
    }

    private Investigation(Guid id, string sourceMode, string? fixtureOutcome)
        : this()
    {
        Id = id;
        SourceMode = sourceMode;
        FixtureOutcome = fixtureOutcome;
    }

    private Investigation(
        Guid id,
        Guid correlationId,
        string sourceMode,
        string? fixtureOutcome,
        TimeProvider timeProvider)
        : this(id, sourceMode, fixtureOutcome)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(correlationId, Guid.Empty);
        ArgumentNullException.ThrowIfNull(timeProvider);

        CorrelationId = correlationId;
        AppendEvent(timeProvider.GetUtcNow());
    }

    public Guid Id { get; private set; }

    /// <summary>
    /// Stable opaque identifier for the safe operator record. It is distinct
    /// from persistence and customer-facing identifiers.
    /// </summary>
    public Guid CorrelationId { get; private set; }

    public string SourceMode { get; private set; } = string.Empty;

    public string? FixtureOutcome { get; private set; }

    public string? SafeMessageCode { get; private set; }

    /// <summary>
    /// A normalised, non-sensitive category for a terminal failure or the
    /// most recently scheduled retry. It is absent while an acquisition is
    /// actively running and for successful/no-data investigations.
    /// </summary>
    public string? FailureCategory { get; private set; }

    /// <summary>
    /// The purchase order that created this investigation. A queued instance
    /// used only by an isolated domain test may keep the default empty value,
    /// but persisted checkout investigations must be linked to one order.
    /// </summary>
    public Guid PurchaseOrderId { get; private set; }

    public InvestigationState State { get; private set; }

    /// <summary>
    /// The number of automatic transient-failure retries that have been
    /// durably scheduled. It is never derived from delivery count.
    /// </summary>
    public int RetryCount { get; private set; }

    /// <summary>
    /// The earliest UTC instant at which a queued retry may be claimed. It is
    /// absent for a new investigation, an active attempt, and a terminal
    /// investigation.
    /// </summary>
    public DateTimeOffset? NextAttemptAtUtc { get; private set; }

    public DateTimeOffset? AcquiringAtUtc { get; private set; }

    public DateTimeOffset? TerminalAtUtc { get; private set; }

    /// <summary>
    /// The single persisted result of a successful investigation. A result is
    /// deliberately absent for queued, active, no-data, and failed states.
    /// </summary>
    public InvestigationResult? Result { get; private set; }

    /// <summary>
    /// One explicit measurement record is attached when current worker flows
    /// reach a terminal state. Individual nullable values mean unavailable,
    /// never zero or an inferred value.
    /// </summary>
    public InvestigationPerformanceEvidence? PerformanceEvidence { get; private set; }

    public IReadOnlyList<InvestigationEvent> Events => _events;

    public static Investigation CreateQueued() => new();

    public static Investigation CreateQueued(Guid id, string sourceMode, string? fixtureOutcome = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);

        return new Investigation(id, sourceMode, fixtureOutcome);
    }

    public static Investigation CreateQueued(
        Guid id,
        Guid correlationId,
        string sourceMode,
        string? fixtureOutcome,
        TimeProvider timeProvider)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentOutOfRangeException.ThrowIfEqual(correlationId, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);
        ArgumentNullException.ThrowIfNull(timeProvider);

        return new Investigation(id, correlationId, sourceMode, fixtureOutcome, timeProvider);
    }

    internal void AttachToPurchaseOrder(Guid purchaseOrderId)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(purchaseOrderId, Guid.Empty);

        if (PurchaseOrderId != Guid.Empty)
        {
            throw new InvalidOperationException("An investigation is already linked to a purchase order.");
        }

        PurchaseOrderId = purchaseOrderId;
    }

    public void StartAcquiring(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State != InvestigationState.Queued)
        {
            throw new InvalidOperationException("Only queued investigations can start acquiring.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        if (NextAttemptAtUtc is { } nextAttemptAtUtc && occurredAtUtc < nextAttemptAtUtc)
        {
            throw new InvalidOperationException("A scheduled retry cannot start before its due time.");
        }

        State = InvestigationState.Acquiring;
        AcquiringAtUtc ??= occurredAtUtc;
        NextAttemptAtUtc = null;
        FailureCategory = null;
        SafeMessageCode = null;
        AppendEvent(occurredAtUtc);
    }

    /// <summary>
    /// Returns a current live investigation to its queue after a classified
    /// transient provider failure. The next claim must wait until the
    /// configured due time; no terminal state or result is fabricated.
    /// </summary>
    public void ScheduleRetry(
        TimeProvider timeProvider,
        string failureCategory,
        string safeMessageCode,
        TimeSpan retryDelay)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCategory);
        ArgumentException.ThrowIfNullOrWhiteSpace(safeMessageCode);
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can schedule a retry.");
        }

        if (retryDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), "A retry delay must be positive.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        State = InvestigationState.Queued;
        RetryCount = checked(RetryCount + 1);
        NextAttemptAtUtc = occurredAtUtc.Add(retryDelay);
        FailureCategory = failureCategory;
        SafeMessageCode = safeMessageCode;
        AppendEvent(occurredAtUtc);
    }

    public void StartProcessing(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can start processing.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        State = InvestigationState.Processing;
        AppendEvent(occurredAtUtc);
    }

    public void CompleteSucceeded(TimeProvider timeProvider, InvestigationResult result)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentNullException.ThrowIfNull(result);
        EnsureNotTerminal();

        if (State != InvestigationState.Processing)
        {
            throw new InvalidOperationException("Only processing investigations can complete successfully.");
        }

        if (Result is not null)
        {
            throw new InvalidOperationException("An investigation already has a result.");
        }

        if (!string.Equals(SourceMode, result.SourceMode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "The result source mode must match the investigation source mode.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        result.AttachToInvestigation(Id);
        Result = result;
        State = InvestigationState.Succeeded;
        TerminalAtUtc = occurredAtUtc;
        AppendEvent(occurredAtUtc);
    }

    public void MarkFailed(
        TimeProvider timeProvider,
        string failureCategory,
        string safeMessageCode)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        ArgumentException.ThrowIfNullOrWhiteSpace(failureCategory);
        ArgumentException.ThrowIfNullOrWhiteSpace(safeMessageCode);
        EnsureNotTerminal();

        if (State is not (InvestigationState.Acquiring or InvestigationState.Processing))
        {
            throw new InvalidOperationException("Only active investigations can fail.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        State = InvestigationState.Failed;
        TerminalAtUtc = occurredAtUtc;
        FailureCategory = failureCategory;
        SafeMessageCode = safeMessageCode;
        AppendEvent(occurredAtUtc);
    }

    public void MarkNoData(TimeProvider timeProvider, string? safeMessageCode = null)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can complete with no data.");
        }

        var occurredAtUtc = timeProvider.GetUtcNow();
        State = InvestigationState.NoData;
        TerminalAtUtc = occurredAtUtc;
        SafeMessageCode = safeMessageCode;
        AppendEvent(occurredAtUtc);
    }

    public void RecordPerformanceEvidence(InvestigationPerformanceEvidence performanceEvidence)
    {
        ArgumentNullException.ThrowIfNull(performanceEvidence);

        if (!IsTerminal(State))
        {
            throw new InvalidOperationException(
                "Performance evidence can be recorded only after an investigation reaches a terminal state.");
        }

        if (PerformanceEvidence is not null)
        {
            throw new InvalidOperationException("An investigation already has performance evidence.");
        }

        performanceEvidence.AttachToInvestigation(Id);
        PerformanceEvidence = performanceEvidence;
    }

    /// <summary>
    /// Derives an observed queue interval only when the persisted lifecycle
    /// contains its original queued event and the later acquiring claim. It
    /// never substitutes a clock reading or estimates missing history.
    /// </summary>
    public TimeSpan? TryGetQueueAge()
    {
        if (AcquiringAtUtc is not { } acquiringAtUtc)
        {
            return null;
        }

        var queuedEvent = _events.SingleOrDefault(item =>
            item.Sequence == 0 && item.State == InvestigationState.Queued);
        if (queuedEvent is null || queuedEvent.OccurredAtUtc > acquiringAtUtc)
        {
            return null;
        }

        return acquiringAtUtc - queuedEvent.OccurredAtUtc;
    }

    private void EnsureNotTerminal()
    {
        if (IsTerminal(State))
        {
            throw new InvalidOperationException("Terminal investigations cannot transition.");
        }
    }

    private static bool IsTerminal(InvestigationState state) =>
        state is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed;

    private void AppendEvent(DateTimeOffset occurredAtUtc)
    {
        if (CorrelationId == Guid.Empty)
        {
            return;
        }

        _events.Add(InvestigationEvent.Create(
            Id,
            _events.Count,
            CorrelationId,
            occurredAtUtc,
            State,
            SourceMode,
            FailureCategory,
            SafeMessageCode));
    }
}

public enum InvestigationState
{
    Queued,
    Acquiring,
    Processing,
    Succeeded,
    NoData,
    Failed
}
