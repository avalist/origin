using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Identity;
using Origin.ServiceDefaults;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();

IModule[] modules = [new IdentityModule()];
foreach (var module in modules)
    module.Register(builder);

builder.Services.AddMessaging([.. modules.Select(module => module.Assembly)]);

var app = builder.Build();

foreach (var module in modules)
    module.MapEndpoints(app);

app.MapDefaultEndpoints();

await app.RunAsync();
