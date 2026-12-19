using DarkVessels.Infrastructure.Operations;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Providers;
using DarkVessels.Infrastructure.Workers;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DarkVessels.Worker;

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
        var sourcePolicySnapshot = builder.Services.ConfigureCheckout(
            sourcePolicyMode,
            sourcePolicyLiveEnabled,
            builder.Configuration["Copernicus:ClientId"],
            builder.Configuration["Copernicus:ClientSecret"],
            builder.Configuration["Copernicus:PreviewRoot"],
    sourcePolicySection.GetValue<bool>("Sentinel2Enabled"));
        var workerPollIntervalSeconds = builder.Configuration.GetValue<int?>("Worker:PollIntervalSeconds")
            ?? throw new InvalidOperationException("Worker:PollIntervalSeconds must be configured.");
        var workerExecutionPolicy = new WorkerExecutionPolicy(
            builder.Configuration["Worker:Name"]
                ?? throw new InvalidOperationException("Worker:Name must be configured."),
            TimeSpan.FromSeconds(workerPollIntervalSeconds));

        builder.Services.AddSingleton(sourcePolicySnapshot);
        builder.Services.AddSingleton(workerExecutionPolicy);
        builder.Services.AddSingleton(TimeProvider.System);
        builder.Services.AddSingleton(DataSelectionDbContextOptions.CreateForPostgres(dataSelectionConnectionString));
        builder.Services.AddSingleton<IWorkerHeartbeatStore, WorkerHeartbeatStore>();
        if (sourcePolicySnapshot.Mode == "live")
        {
            builder.Services.AddSingleton<ISafeMessageCatalog>(FixtureSafeMessageCatalog.LoadEmbedded());
            builder.Services.AddSingleton<ISafeOperationalDiagnosticRecorder, SafeOperationalDiagnosticRecorder>();
            builder.Services.AddSingleton(new ProviderRetryPolicy(2, TimeSpan.FromSeconds(30)));
            builder.Services.AddSingleton<ProviderTerminalOutcomeProcessor>();
            builder.Services.AddSingleton<IConfirmedLiveOrderWorkerTransaction, ConfirmedLiveOrderWorkerTransaction>();
            builder.Services.AddSingleton<IFixtureWorkerCycle, LiveWorkerCycle>();
        }
        else
        {
            builder.Services.AddSingleton<IFixtureOutcomeCatalog>(FixtureOutcomeCatalog.LoadEmbedded());
            builder.Services.AddSingleton<IFixtureInvestigationProcessor, FixtureInvestigationProcessor>();
            builder.Services.AddSingleton<IFixtureWorkerCycle, FixtureWorkerCycle>();
        }

        builder.Services.AddHostedService<FixtureInvestigationWorker>();
    }
}
