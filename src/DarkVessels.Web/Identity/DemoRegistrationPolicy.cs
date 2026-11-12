using DarkVessels.Domain.Sources;

namespace DarkVessels.Web.Identity;

/// <summary>
/// Keeps demonstration account creation explicitly confined to the fixture
/// identity profile. It is deliberately not a production registration policy.
/// </summary>
public sealed class DemoRegistrationPolicy
{
    private const string FixtureMode = "fixture";

    private DemoRegistrationPolicy(bool isEnabled)
    {
        IsEnabled = isEnabled;
    }

    public bool IsEnabled { get; }

    public static DemoRegistrationPolicy Create(
        bool isConfiguredEnabled,
        bool fixtureIdentitySeedEnabled,
        SourcePolicySnapshot sourcePolicySnapshot)
    {
        ArgumentNullException.ThrowIfNull(sourcePolicySnapshot);

        if (!isConfiguredEnabled)
        {
            return new DemoRegistrationPolicy(isEnabled: false);
        }

        if (!fixtureIdentitySeedEnabled ||
            !string.Equals(sourcePolicySnapshot.Mode, FixtureMode, StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                "Demo registration can be enabled only for the seeded fixture identity profile.");
        }

        return new DemoRegistrationPolicy(isEnabled: true);
    }
}
