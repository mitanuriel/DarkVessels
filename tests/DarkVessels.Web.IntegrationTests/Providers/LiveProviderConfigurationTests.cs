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
        Assert.Null(factory.Services.GetService<IInvestigationDataProvider>());
        Assert.Null(factory.Services.GetService<IProviderPreviewStore>());
    }

    [Fact]
    public void Composition_WhenLiveModeLacksPrivateStorage_FailsBeforeAProviderCanBeConstructed()
    {
        using var factory = new LiveModeFixtureWebFactory();

        Assert.Throws<ArgumentException>(() => factory.CreateClient());
    }

    [Fact]
    public void LiveCheckout_RequiresExplicitConfigurationAndAnIsolatedStore()
    {
        using var factory = new LiveModeFixtureWebFactory(includeStorage: true);
        Assert.True(factory.Services.GetRequiredService<LiveProviderPolicy>().CanContactProvider);
        Assert.IsType<GuardedLiveDataProvider>(factory.Services.GetRequiredService<IInvestigationDataProvider>());
        Assert.Equal("live", factory.Services.GetRequiredService<DarkVessels.Domain.Sources.SourcePolicySnapshot>().Mode);
    }

    private sealed class CredentialedFixtureWebFactory : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ];
    }

    private sealed class LiveModeFixtureWebFactory(bool includeStorage = false) : DarkVesselsWebFactory
    {
        protected override IReadOnlyCollection<KeyValuePair<string, string?>> AdditionalConfiguration =>
        [
            new("SourcePolicy:Mode", "Live"),
            new("DemoRegistration:Enabled", "false"),
            new("Copernicus:PreviewRoot", includeStorage ? Path.Combine(Path.GetTempPath(), "dv-preview-test") : null),
            new("SourcePolicy:LiveEnabled", "true"),
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ];
    }
}
