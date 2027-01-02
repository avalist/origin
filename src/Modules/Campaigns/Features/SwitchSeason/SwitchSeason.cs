using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Features.Shared;

namespace Origin.Modules.Campaigns.Features.SwitchSeason;

/// <summary>The version that the operator saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record SeenSeason([property: JsonRequired] int Version);

/// <summary>Lets brands ask to join, for the first time or again.</summary>
internal sealed record OpenSeasonCommand(Guid Id, int Version) : ICommand<Result<SeasonResponse>>;

/// <summary>Ends new requests only.</summary>
internal sealed record CloseSeasonCommand(Guid Id, int Version) : ICommand<Result<SeasonResponse>>;

internal sealed class SwitchSeasonHandler(SeasonStore seasons)
    : ICommandHandler<OpenSeasonCommand, Result<SeasonResponse>>, ICommandHandler<CloseSeasonCommand, Result<SeasonResponse>>
{
    public Task<Result<SeasonResponse>> Handle(OpenSeasonCommand request, CancellationToken cancellationToken) =>
        seasons.ChangeAsync(request.Id, "season.opened",
            (counted, now) => counted.Season.Open(request.Version, now), cancellationToken);

    public Task<Result<SeasonResponse>> Handle(CloseSeasonCommand request, CancellationToken cancellationToken) =>
        seasons.ChangeAsync(request.Id, "season.closed",
            (counted, now) => counted.Season.Close(request.Version, now), cancellationToken);
}

internal static class SwitchSeasonEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/{id:guid}/open",
                async (Guid id, SeenSeason body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new OpenSeasonCommand(id, body.Version), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<SeasonResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("OpenSeason")
            .WithTags("Admin");

        endpoints.MapPost("/{id:guid}/close",
                async (Guid id, SeenSeason body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new CloseSeasonCommand(id, body.Version), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<SeasonResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("CloseSeason")
            .WithTags("Admin");
    }
}
