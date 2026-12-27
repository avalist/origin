using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Persistence;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.ReferenceModule;

/// <summary>A complete module that exists only in tests. It proves the shared module setup and never ships.</summary>
internal sealed class ReferenceTestModule : IModule
{
    public Assembly Assembly => typeof(ReferenceTestModule).Assembly;

    public void Register(IHostApplicationBuilder builder) =>
        builder.Services.AddModuleDbContext<ReferenceDbContext>(builder.Configuration, ReferenceDbContext.Schema);

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);

    public Task MigrateAsync(string connectionString, CancellationToken cancellationToken) =>
        ModuleDatabase.MigrateAsync<ReferenceDbContext>(
            connectionString, ReferenceDbContext.Schema, options => new ReferenceDbContext(options), cancellationToken);
}
