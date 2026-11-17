namespace DarkVessels.Infrastructure.Workers;

/// <summary>
/// Explicit storage boundary for private preview staging files. The policy is
/// injected by a future composition root; it is not enabled by default.
/// </summary>
public sealed class PreviewTemporaryFileRetentionPolicy
{
    private static readonly TimeSpan MinimumInterval = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan MaximumTemporaryFileAge = TimeSpan.FromDays(30);
    private static readonly TimeSpan MaximumSweepInterval = TimeSpan.FromHours(24);

    public PreviewTemporaryFileRetentionPolicy(
        TimeSpan temporaryFileMaximumAge,
        TimeSpan sweepInterval)
    {
        if (temporaryFileMaximumAge < MinimumInterval ||
            temporaryFileMaximumAge > MaximumTemporaryFileAge)
        {
            throw new ArgumentOutOfRangeException(
                nameof(temporaryFileMaximumAge),
                "The temporary-file maximum age must be between one minute and thirty days.");
        }

        if (sweepInterval < MinimumInterval || sweepInterval > MaximumSweepInterval)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sweepInterval),
                "The retention sweep interval must be between one minute and twenty-four hours.");
        }

        TemporaryFileMaximumAge = temporaryFileMaximumAge;
        SweepInterval = sweepInterval;
    }

    public TimeSpan TemporaryFileMaximumAge { get; }

    public TimeSpan SweepInterval { get; }
}
