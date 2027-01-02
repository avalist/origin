using Origin.BackgroundJobs;
using Origin.BuildingBlocks.Modules;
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

// Keep this list the same as the API. ModuleListTests enforces it.
IModule[] modules = [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(), new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule()];

await WorkerHost.CreateBuilder(args, modules).BuildWorker().RunAsync();
