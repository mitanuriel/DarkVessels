using DarkVessels.Domain.Sources;
using DarkVessels.Infrastructure.Outcomes;
using DarkVessels.Infrastructure.Persistence;
using DarkVessels.Infrastructure.Workers;
using DarkVessels.Worker;

var builder = Host.CreateApplicationBuilder(args);

var dataSelectionConnectionString = builder.Configuration.GetConnectionString("DarkVessels")
    ?? throw new InvalidOperationException("ConnectionStrings:DarkVessels must be configured.");
var sourcePolicySection = builder.Configuration.GetSection("SourcePolicy");
var sourcePolicyLiveEnabled = sourcePolicySection.GetValue<bool?>("LiveEnabled")
    ?? throw new InvalidOperationException("SourcePolicy:LiveEnabled must be configured.");
var sourcePolicySnapshot = SourcePolicySnapshot.CreateFixtureOnly(
    sourcePolicySection["Mode"],
    sourcePolicyLiveEnabled);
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
builder.Services.AddSingleton<IFixtureOutcomeCatalog>(FixtureOutcomeCatalog.LoadEmbedded());
builder.Services.AddSingleton<IFixtureInvestigationProcessor, FixtureInvestigationProcessor>();
builder.Services.AddSingleton<IWorkerHeartbeatStore, WorkerHeartbeatStore>();
builder.Services.AddSingleton<IFixtureWorkerCycle, FixtureWorkerCycle>();
builder.Services.AddHostedService<FixtureInvestigationWorker>();

var host = builder.Build();
await host.RunAsync();
