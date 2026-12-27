using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Audit.Infrastructure.Persistence;

namespace Origin.Modules.Audit;

public sealed class AuditModule : IModule
{
    public Assembly Assembly => typeof(AuditModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<AuditDbContext>(builder.Configuration, AuditDbContext.Schema);
        builder.Services.TryAddSingleton(TimeProvider.System);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<AuditDbContext>(
            connectionString, AuditDbContext.Schema, options => new AuditDbContext(options), cancellationToken);
}