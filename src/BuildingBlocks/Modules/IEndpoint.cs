using Microsoft.AspNetCore.Routing;

namespace Origin.BuildingBlocks.Modules;

public interface IEndpoint
{
    static abstract void MapEndpoint(IEndpointRouteBuilder endpoints);
}
