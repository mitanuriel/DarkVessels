namespace DarkVessels.Domain.Investigations;

public sealed class Investigation
{
    private Investigation()
    {
        State = InvestigationState.Queued;
    }

    public InvestigationState State { get; private set; }

    public DateTimeOffset? AcquiringAtUtc { get; private set; }

    public static Investigation CreateQueued() => new();

    public void StartAcquiring(TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        State = InvestigationState.Acquiring;
        AcquiringAtUtc = timeProvider.GetUtcNow();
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
