using DarkVessels.Infrastructure.Providers;
using DarkVessels.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DarkVessels.Infrastructure.IntegrationTests.Workers;

public sealed class WorkerCompositionTests
{
    [Fact]
    public void Configure_WhenFixtureModeHasCredentialLikeValues_RegistersDisabledLivePolicy()
    {
        var builder = CreateBuilder(
        [
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ]);

        WorkerComposition.Configure(builder);
        using var host = builder.Build();

        var policy = host.Services.GetRequiredService<LiveProviderPolicy>();

        Assert.Equal(LiveProviderAvailability.Disabled, policy.Availability);
        Assert.False(policy.CanContactProvider);
    }

    [Fact]
    public void Configure_WhenLiveModeLacksPrivateStorage_FailsBeforeAProviderCanBeConstructed()
    {
        var builder = CreateBuilder(
        [
            new("SourcePolicy:Mode", "Live"),
            new("SourcePolicy:LiveEnabled", "true"),
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ]);

        Assert.Throws<ArgumentException>(() => WorkerComposition.Configure(builder));
    }

    [Fact]
    public void LiveWorker_ComposesConfirmedOrderTransactionOnlyWithExplicitConfiguration()
    {
        var builder = CreateBuilder(
        [
            new("SourcePolicy:Mode", "Live"),
            new("SourcePolicy:LiveEnabled", "true"),
            new("Copernicus:PreviewRoot", Path.Combine(Path.GetTempPath(), "dv-preview-test")),
            new("Copernicus:ClientId", "test-client-id"),
            new("Copernicus:ClientSecret", "test-client-secret")
        ]);
        WorkerComposition.Configure(builder);
        using var host = builder.Build();
        Assert.NotNull(host.Services.GetRequiredService<DarkVessels.Infrastructure.Workers.IConfirmedLiveOrderWorkerTransaction>());
    }

    private static HostApplicationBuilder CreateBuilder(
        IReadOnlyCollection<KeyValuePair<string, string?>> additionalConfiguration)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(
        [
            new KeyValuePair<string, string?>("ConnectionStrings:DarkVessels", "Host=127.0.0.1;Port=1;Database=darkvessels_unconfigured;Username=not_used"),
            new KeyValuePair<string, string?>("SourcePolicy:Mode", "Fixture"),
            new KeyValuePair<string, string?>("SourcePolicy:LiveEnabled", "false"),
            new KeyValuePair<string, string?>("Worker:Name", "fixture-investigation-worker"),
            new KeyValuePair<string, string?>("Worker:PollIntervalSeconds", "10")
        ]);
        builder.Configuration.AddInMemoryCollection(additionalConfiguration);

        return builder;
    }
}
