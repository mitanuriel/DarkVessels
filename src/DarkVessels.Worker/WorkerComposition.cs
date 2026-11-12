using DarkVessels.Domain.Sources;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DarkVessels.Worker;

/// <summary>
/// Configures the local worker composition. It deliberately retains the
/// fixture-only source policy until a later, separately approved live adapter
/// can replace the fixture worker flow.
/// </summary>
public static class WorkerComposition
{
    public static void Configure(HostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var dataSelectionConnectionString = builder.Configuration.GetConnectionString("DarkVessels")
            ?? throw new InvalidOperationException("ConnectionStrings:DarkVessels must be configured.");
        var sourcePolicySection = builder.Configuration.GetSection("SourcePolicy");
        var sourcePolicyMode = sourcePolicySection["Mode"];
        var sourcePolicyLiveEnabled = sourcePolicySection.GetValue<bool?>("LiveEnabled")
            ?? throw new InvalidOperationException("SourcePolicy:LiveEnabled must be configured.");
        var liveProviderPolicy = LiveProviderPolicy.Create(
            sourcePolicyMode,
            sourcePolicyLiveEnabled,
            CopernicusCredentialPresence.IsComplete(
                builder.Configuration["Copernicus:ClientId"],
                builder.Configuration["Copernicus:ClientSecret"]));
        var sourcePolicySnapshot = SourcePolicySnapshot.CreateFixtureOnly(
            sourcePolicyMode,
            sourcePolicyLiveEnabled);
        var workerPollIntervalSeconds = builder.Configuration.GetValue<int?>("Worker:PollIntervalSeconds")
            ?? throw new InvalidOperationException("Worker:PollIntervalSeconds must be configured.");
        var workerExecutionPolicy = new WorkerExecutionPolicy(
            builder.Configuration["Worker:Name"]
                ?? throw new InvalidOperationException("Worker:Name must be configured."),
            TimeSpan.FromSeconds(workerPollIntervalSeconds));

        builder.Services.AddSingleton(sourcePolicySnapshot);
        builder.Services.AddSingleton(liveProviderPolicy);
        builder.Services.AddSingleton(workerExecutionPolicy);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(DataSelectionDbContextOptions.CreateForPostgres(dataSelectionConnectionString));
        builder.Services.AddSingleton<IFixtureOutcomeCatalog>(FixtureOutcomeCatalog.LoadEmbedded());
        builder.Services.AddSingleton<IFixtureInvestigationProcessor, FixtureInvestigationProcessor>();
        builder.Services.AddSingleton<IWorkerHeartbeatStore, WorkerHeartbeatStore>();
        builder.Services.AddSingleton<IFixtureWorkerCycle, FixtureWorkerCycle>();
        builder.Services.AddHostedService<FixtureInvestigationWorker>();
    }
}
