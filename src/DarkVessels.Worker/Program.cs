using DarkVessels.Worker;

var builder = Host.CreateApplicationBuilder(args);
WorkerComposition.Configure(builder);

var host = builder.Build();
await host.RunAsync();
