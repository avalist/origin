using System.Reflection;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;

namespace Origin.BackgroundJobs.TestWorker;

/// <summary>Publishes and handles synthetic events that succeed, fail, hang or kill the worker on demand.</summary>
public sealed class JobsModule : IModule
{
    public Assembly Assembly => typeof(JobsModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<JobsDbContext>(builder.Configuration, JobsDbContext.Schema);
        builder.Services.AddOutbox<JobsDbContext>()
            .AddEventHandler<JobRequested, JobHandler, JobsDbContext>("job")
            .AddEventHandler<JobSplit, FirstHandler, JobsDbContext>("first")
            .AddEventHandler<JobSplit, SecondHandler, JobsDbContext>("second")
            .AddEventHandler<JobVersioned, VersionHandler, JobsDbContext>("version");
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        // The worker maps no module endpoints, and this module has none.
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<JobsDbContext>(
            connectionString, JobsDbContext.Schema, options => new JobsDbContext(options), cancellationToken);
}
