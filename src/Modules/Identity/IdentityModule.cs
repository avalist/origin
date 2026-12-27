using System.Reflection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Hosting;
using Origin.BuildingBlocks.Modules;

namespace Origin.Modules.Identity;

public sealed class IdentityModule : IModule
{
    public Assembly Assembly => typeof(IdentityModule).Assembly;

    public void Register(IHostApplicationBuilder builder)
    {
        // The module has no services yet. R1-FS02 adds the first ones.
    }

    public void MapEndpoints(IEndpointRouteBuilder endpoints) => endpoints.MapAssemblyEndpoints(Assembly);
}
