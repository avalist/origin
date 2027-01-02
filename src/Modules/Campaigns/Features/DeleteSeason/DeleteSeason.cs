using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Features.Shared;

namespace Origin.Modules.Campaigns.Features.DeleteSeason;

/// <summary>Only for a season that was never opened.</summary>
internal sealed record DeleteSeasonCommand(Guid Id, int Version) : ICommand<Result>;

internal sealed class DeleteSeasonHandler(SeasonStore seasons) : ICommandHandler<DeleteSeasonCommand, Result>
{
    public Task<Result> Handle(DeleteSeasonCommand request, CancellationToken cancellationToken) =>
        seasons.DeleteAsync(request.Id, request.Version, cancellationToken);
}

internal static class DeleteSeasonEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete("/{id:guid}",
                async (Guid id, int version, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new DeleteSeasonCommand(id, version), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DeleteSeason")
            .WithTags("Admin");
}
