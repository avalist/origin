using Origin.BackgroundJobs;
using Origin.BackgroundJobs.TestWorker;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Engagement;
using Origin.Modules.Identity;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.Modules.Notification;
using Origin.Modules.Seller;

// The real worker with one more module, in a process that tests can kill. It never ships.
await WorkerHost.CreateBuilder(args, [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(),
        new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule(), new JobsModule()])
    .BuildWorker().RunAsync();
