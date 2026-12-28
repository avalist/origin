using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Infrastructure;
using Origin.Modules.Operations.Infrastructure.Persistence;

namespace Origin.Modules.Operations;

public sealed class OperationsModule : IModule
{
    public Assembly Assembly => typeof(OperationsModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        var services = builder.Services;
        services.AddModuleDbContext<OperationsDbContext>(builder.Configuration, OperationsDbContext.Schema);
        services.TryAddSingleton(TimeProvider.System);
        services.AddRecoverySettings();
        services.AddMetrics().AddSingleton<StageMetrics>();
        services.AddScoped<IActivityGate, ActivityGate>();
        services.AddScoped<StageStore>();
        services.AddOutbox<OperationsDbContext>();
        services.AddOutboxAdministration();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<OperationsDbContext>(
            connectionString, OperationsDbContext.Schema, options => new OperationsDbContext(options), cancellationToken);
}
