using DarkVessels.Infrastructure.Providers;
using DarkVessels.Web.IntegrationTests.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace DarkVessels.Web.IntegrationTests.Providers;

public sealed class LiveProviderConfigurationTests
{
    [Fact]
    public void Composition_WhenFixtureModeHasCredentialLikeValues_RegistersDisabledLivePolicy()
    {
        using var factory = new CredentialedFixtureWebFactory();

        var policy = factory.Services.GetRequiredService<LiveProviderPolicy>();

        Assert.Equal(LiveProviderAvailability.Disabled, policy.Availability);
        Assert.False(policy.CanContactProvider);
    }

    [Fact]
    public void Composition_WhenLiveModeIsConfiguredEvenWithCredentials_FailsBeforeAProviderCanBeConstructed()
    {
        using var factory = new LiveModeFixtureWebFactory();

        Assert.Throws<ArgumentException>(() => factory.CreateClient());
    }

    private sealed class CredentialedFixtureWebFactory : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ];
    }

    private sealed class LiveModeFixtureWebFactory : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("SourcePolicy:Mode", "Live"),
            new("SourcePolicy:LiveEnabled", "true"),
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ];
    }
}
