namespace DarkVessels.Domain.Investigations;

public sealed class Investigation
{
    private Investigation()
    {
        State = InvestigationState.Queued;
    }

    public InvestigationState State { get; private set; }

    public DateTimeOffset? AcquiringAtUtc { get; private set; }

    public DateTimeOffset? TerminalAtUtc { get; private set; }

    public static Investigation CreateQueued() => new();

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

    public void MarkFailed(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State is not (InvestigationState.Acquiring or InvestigationState.Processing))
        {
            throw new InvalidOperationException("Only active investigations can fail.");
        }

        State = InvestigationState.Failed;
        TerminalAtUtc = timeProvider.GetUtcNow();
    }

    public void MarkNoData(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);
        EnsureNotTerminal();

        if (State != InvestigationState.Acquiring)
        {
            throw new InvalidOperationException("Only acquiring investigations can complete with no data.");
        }

        State = InvestigationState.NoData;
        TerminalAtUtc = timeProvider.GetUtcNow();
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
