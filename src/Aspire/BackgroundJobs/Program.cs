using Origin.BackgroundJobs;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Operations;

// Keep this list the same as the API. ModuleListTests enforces it.
IModule[] modules = [new IdentityModule(), new AuditModule(), new OperationsModule()];

await WorkerHost.CreateBuilder(args, modules).BuildWorker().RunAsync();
