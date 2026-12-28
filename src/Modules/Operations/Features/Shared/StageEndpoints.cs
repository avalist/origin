using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Operations.Features.Shared;

internal static class StageEndpoints
{
    public const string Path = "/admin/stage-controls";

    public static RouteHandlerBuilder AsStageChange(this RouteHandlerBuilder endpoint, string name, params int[] problems) =>
        endpoint.RequirePermission(Permissions.StageManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems([
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, .. problems
            ])
            .WithName(name)
            .WithTags("Admin");
}
