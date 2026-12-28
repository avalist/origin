using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;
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
        services.TryAddSingleton(provider => RecoverySettings.Read(provider.GetRequiredService<IConfiguration>()));
        services.AddMetrics().AddSingleton<StageMetrics>();
        services.AddScoped<IActivityGate, ActivityGate>();
        services.AddScoped<StageStore>();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<OperationsDbContext>(
            connectionString, OperationsDbContext.Schema, options => new OperationsDbContext(options), cancellationToken);
}
