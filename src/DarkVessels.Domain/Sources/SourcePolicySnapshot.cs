namespace DarkVessels.Domain.Sources;

/// <summary>
/// The active source policy stored with a selection.
/// </summary>
public sealed class SourcePolicySnapshot
{
    private const string FixtureMode = "fixture";

    private SourcePolicySnapshot(string mode)
    {
        Mode = mode;
    }

    public string Mode { get; }

    public static SourcePolicySnapshot CreateLive() => new("live");

    public static SourcePolicySnapshot CreateFixtureOnly(string? configuredMode, bool liveEnabled)
    {
        if (!string.Equals(configuredMode, FixtureMode, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException(
                "Only fixture source mode is supported in this platform slice.",
                nameof(configuredMode));
        }

        if (liveEnabled)
        {
            throw new ArgumentException(
                "Live source enablement is not supported in this platform slice.",
                nameof(liveEnabled));
        }

        return new SourcePolicySnapshot(FixtureMode);
    }
}
