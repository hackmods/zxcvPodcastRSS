using FeedForge.Infrastructure;
using FeedForge.Infrastructure.Persistence;
using Hangfire;

var builder = Host.CreateApplicationBuilder(args);
builder.Services.AddFeedForgeInfrastructure(builder.Configuration);

var host = builder.Build();
await SeedData.InitializeAsync(host.Services);

// Worker hosts Hangfire server; jobs may also be processed by the API in local/dev.
host.Run();
