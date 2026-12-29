using System.Reflection;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue;

public sealed class CatalogueModule : IModule
{
    public Assembly Assembly => typeof(CatalogueModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.Services.AddModuleDbContext<CatalogueDbContext>(builder.Configuration, CatalogueDbContext.Schema);
        builder.Services.TryAddSingleton(TimeProvider.System);
        builder.Services.AddRecoverySettings();
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints)
    {
        ArgumentNullException.ThrowIfNull(endpoints);
        if (!endpoints.ServiceProvider.GetRequiredService<IHostEnvironment>().IsDevelopment())
            return;

        endpoints.MapGroup("/admin/taxonomy")
            .RequirePermission(Permissions.TaxonomyManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .AddEndpointFilter((context, next) =>
                context.HttpContext.RequestServices.GetRequiredService<RecoverySettings>().Hold == RecoveryHold.Off
                    ? next(context)
                    : ValueTask.FromResult<object?>(Result.Failure(
                            Error.Forbidden("recovery_hold", "Taxonomy management is held during recovery."))
                        .ToHttpResult(() => TypedResults.NoContent())))
            .MapAssemblyEndpoints(Assembly);
    }

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<CatalogueDbContext>(
            connectionString, CatalogueDbContext.Schema, options => new(options), cancellationToken);
}
