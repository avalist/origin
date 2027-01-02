using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Engagement;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.Modules.Seller;
using Origin.ServiceDefaults;
using Origin.WebApi.Health;

var builder = WebApplication.CreateBuilder(args);
builder.AddServiceDefaults();
builder.Logging.HideDatabaseErrorMessages();
builder.Services.AddHealthChecks()
    .AddCheck<PostgresReadinessCheck>("postgres", timeout: PostgresReadinessCheck.Timeout);

// Keep this list the same as the MigrationService. ModuleListTests enforces it.
IModule[] modules = [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(), new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule()];
foreach (var module in modules)
    module.Register(builder);

builder.Services.AddMessaging([.. modules.Select(module => module.Assembly)]);

builder.Services.AddApiConventions();
builder.Services.AddOpenApi("v1");

var app = builder.Build();
app.UseApiProblems();
app.UseApiSecurity(app.Configuration);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwaggerUI(options => options.SwaggerEndpoint("/openapi/v1.json", "Origin API v1"));
}

var api = app.MapApi().DenyByDefault();
api.MapAssemblyEndpoints(typeof(Program).Assembly);
foreach (var module in modules)
    module.MapEndpoints(api);

app.MapDefaultEndpoints();

await app.RunAsync();
