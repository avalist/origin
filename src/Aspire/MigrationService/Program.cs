using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.MigrationService;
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

var builder = Host.CreateApplicationBuilder(args);
builder.AddServiceDefaults();

// Keep this list the same as the API. ModuleListTests enforces it.
IModule[] modules = [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(), new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule()];
var connectionString = builder.Configuration.GetRequiredConnectionString(ModuleDatabase.MigrationsConnectionName);

using var host = builder.Build();
await host.StartAsync();

var logger = host.Services.GetRequiredService<ILogger<MigrationRunner>>();
var stopping = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
var succeeded = await new MigrationRunner(modules, connectionString, logger).RunAsync(stopping);

await host.StopAsync(CancellationToken.None);
return succeeded ? 0 : 1;
