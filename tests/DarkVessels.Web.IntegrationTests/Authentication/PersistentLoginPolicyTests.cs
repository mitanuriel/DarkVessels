using DarkVessels.Web.Identity;

namespace DarkVessels.Web.IntegrationTests.Authentication;

public sealed class PersistentLoginPolicyTests
{
    [Fact]
    public void Create_WhenValueIsAbsent_UsesThirtyDays()
    {
        var policy = PersistentLoginPolicy.Create(configuredDays: null);

        Assert.Equal(TimeSpan.FromDays(30), policy.Lifetime);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(30)]
    [InlineData(90)]
    public void Create_WhenValueIsWithinBounds_UsesConfiguredDays(int configuredDays)
    {
        var policy = PersistentLoginPolicy.Create(configuredDays);

        Assert.Equal(TimeSpan.FromDays(configuredDays), policy.Lifetime);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(91)]
    public void Create_WhenValueIsOutsideBounds_FailsClosed(int configuredDays)
    {
        var exception = Assert.Throws<InvalidOperationException>(() =>
            PersistentLoginPolicy.Create(configuredDays));

        Assert.Equal(
            "Authentication:PersistentLoginDays must be between 1 and 90.",
            exception.Message);
    }
}
