using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public Assembly Assembly => typeof(IdentityModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<IdentityDbContext>(builder.Configuration, IdentityDbContext.Schema);
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<IdentityDbContext>(
            connectionString, IdentityDbContext.Schema, options => new IdentityDbContext(options), cancellationToken);
}
