using DarkVessels.Domain.Sources;
using DarkVessels.Web.Identity;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class DemoRegistrationPolicyTests
{
    [Fact]
    public void Create_WhenNotExplicitlyEnabled_ReturnsDisabledPolicy()
    {
        var policy = DemoRegistrationPolicy.Create(
            isConfiguredEnabled: false,
            fixtureIdentitySeedEnabled: true,
            SourcePolicySnapshot.CreateFixtureOnly("fixture", liveEnabled: false));

        Assert.False(policy.IsEnabled);
    }

    [Fact]
    public void Create_WhenEnabledForSeededFixtureIdentity_ReturnsEnabledPolicy()
    {
        var policy = DemoRegistrationPolicy.Create(
            isConfiguredEnabled: true,
            fixtureIdentitySeedEnabled: true,
            SourcePolicySnapshot.CreateFixtureOnly("fixture", liveEnabled: false));

        Assert.True(policy.IsEnabled);
    }

    [Fact]
    public void Create_WhenEnabledWithoutSeededFixtureIdentity_FailsClosed()
    {
        var exception = Assert.Throws<InvalidOperationException>(() => DemoRegistrationPolicy.Create(
            isConfiguredEnabled: true,
            fixtureIdentitySeedEnabled: false,
            SourcePolicySnapshot.CreateFixtureOnly("fixture", liveEnabled: false)));

        Assert.Equal(
            "Demo registration can be enabled only for the seeded fixture identity profile.",
            exception.Message);
    }
}
