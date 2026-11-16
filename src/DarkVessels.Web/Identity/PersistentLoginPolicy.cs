namespace DarkVessels.Web.Identity;

public sealed record PersistentLoginPolicy
{
    private const int DefaultDays = 30;
    private const int MaximumDays = 90;

    private PersistentLoginPolicy(TimeSpan lifetime)
    {
        Lifetime = lifetime;
    }

    public TimeSpan Lifetime { get; }

    public static PersistentLoginPolicy Create(int? configuredDays)
    {
        var days = configuredDays ?? DefaultDays;
        if (days is < 1 or > MaximumDays)
        {
            throw new InvalidOperationException(
                "Authentication:PersistentLoginDays must be between 1 and 90.");
        }

        return new PersistentLoginPolicy(TimeSpan.FromDays(days));
    }
}
