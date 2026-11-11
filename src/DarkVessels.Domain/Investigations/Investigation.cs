namespace DarkVessels.Domain.Investigations;

public sealed class Investigation
{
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

    public Guid Id { get; private set; }

    public string SourceMode { get; private set; } = string.Empty;

    public string? FixtureOutcome { get; private set; }

    public string? SafeMessageCode { get; private set; }

    /// <summary>
    /// A normalised, non-sensitive category for a terminal failed outcome.
    /// It is intentionally absent for queued, active, successful, and
    /// no-data investigations.
    /// </summary>
    public string? FailureCategory { get; private set; }

    /// <summary>
    /// The purchase order that created this investigation. A queued instance
    /// used only by an isolated domain test may keep the default empty value,
    /// but persisted checkout investigations must be linked to one order.
    /// </summary>
    public Guid PurchaseOrderId { get; private set; }

    public InvestigationState State { get; private set; }

    public DateTimeOffset? AcquiringAtUtc { get; private set; }

    public DateTimeOffset? TerminalAtUtc { get; private set; }

    /// <summary>
    /// The single persisted result of a successful investigation. A result is
    /// deliberately absent for queued, active, no-data, and failed states.
    /// </summary>
    public InvestigationResult? Result { get; private set; }

    public static Investigation CreateQueued() => new();

    public static Investigation CreateQueued(Guid id, string sourceMode, string? fixtureOutcome = null)
    {
        ArgumentOutOfRangeException.ThrowIfEqual(id, Guid.Empty);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceMode);

        return new Investigation(id, sourceMode, fixtureOutcome);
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

        State = InvestigationState.Acquiring;
        AcquiringAtUtc = timeProvider.GetUtcNow();
    }

    public void StartProcessing()
    {
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can start processing.");
        }

        State = InvestigationState.Processing;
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

        result.AttachToInvestigation(Id);
        Result = result;
        State = InvestigationState.Succeeded;
        TerminalAtUtc = timeProvider.GetUtcNow();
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

        State = InvestigationState.Failed;
        TerminalAtUtc = timeProvider.GetUtcNow();
        FailureCategory = failureCategory;
        SafeMessageCode = safeMessageCode;
    }

    public void MarkNoData(TimeProvider timeProvider, string? safeMessageCode = null)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can complete with no data.");
        }

        State = InvestigationState.NoData;
        TerminalAtUtc = timeProvider.GetUtcNow();
        SafeMessageCode = safeMessageCode;
    }

    private void EnsureNotTerminal()
    {
        if (State is InvestigationState.Succeeded or InvestigationState.NoData or InvestigationState.Failed)
        {
            throw new InvalidOperationException("Terminal investigations cannot transition.");
        }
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
