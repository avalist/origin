using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Identity;
using Origin.ServiceDefaults;
using Origin.WebApi.Health;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Services.AddHealthChecks()
    .AddCheck<PostgresReadinessCheck>("postgres", timeout: PostgresReadinessCheck.Timeout);

// Keep this list the same as the MigrationService. ModuleListTests enforces it.
IModule[] modules = [new IdentityModule()];
foreach (var module in modules)
    module.Register(builder);

builder.Services.AddMessaging([.. modules.Select(module => module.Assembly)]);

var app = builder.Build();

foreach (var module in modules)
    module.MapEndpoints(app);

app.MapDefaultEndpoints();

await app.RunAsync();
