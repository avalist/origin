using Npgsql;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Security;
using Origin.ServiceDefaults;

namespace Origin.BackgroundJobs;

/// <summary>
/// The only process that does background work. It is a web host because modules register services that need one, but
/// it serves nothing except the health endpoints.
/// </summary>
public static class WorkerHost
{
    public static WebApplicationBuilder CreateBuilder(string[] args, IReadOnlyList<IModule> modules)
    {
        ArgumentNullException.ThrowIfNull(modules);
        var builder = WebApplication.CreateBuilder(args);
        builder.AddServiceDefaults();
        builder.Logging.HideDatabaseErrorMessages();

        var options = builder.Configuration.GetSection(OutboxOptions.Section).Get<OutboxOptions>() ?? new OutboxOptions();
        // Every module uses this one connection string, so they share one pool with this limit.
        builder.Configuration[$"ConnectionStrings:{ModuleDatabase.ConnectionName}"] = new NpgsqlConnectionStringBuilder(
            builder.Configuration.GetRequiredConnectionString(ModuleDatabase.ConnectionName))
        {
            MaxPoolSize = options.MaxConnections
        }.ConnectionString;
        // Leaves time to record results after the grace period.
        builder.Services.Configure<HostOptions>(host => host.ShutdownTimeout = options.ShutdownGrace + TimeSpan.FromSeconds(5));

        foreach (var module in modules)
            module.Register(builder);
        builder.Services.AddMessaging([.. modules.Select(module => module.Assembly)]);
        builder.Services.AddMetrics().AddSingleton<SecurityMetrics>();
        builder.Services.AddOutboxDispatcher(builder.Configuration);
        return builder;
    }

    public static WebApplication BuildWorker(this WebApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var app = builder.Build();
        app.MapDefaultEndpoints();
        return app;
    }
}
