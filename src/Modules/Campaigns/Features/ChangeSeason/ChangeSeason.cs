using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;

namespace Origin.Modules.Campaigns.Features.ChangeSeason;

/// <summary>Replaces the whole content. <c>Version</c> is the one that the operator saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record SeasonReplacement(
    [property: JsonRequired] int Version, string? Name = null, string? Text = null, DateOnly? FirstDay = null,
    DateOnly? LastDay = null, DateOnly? LastRequestDay = null, int? ProductLimit = null) : ISeasonContentInput;

internal sealed record ChangeSeasonCommand(Guid Id, int Version, SeasonContent Content) : ICommand<Result<SeasonResponse>>;

internal sealed class ChangeSeasonHandler(SeasonStore seasons)
    : ICommandHandler<ChangeSeasonCommand, Result<SeasonResponse>>
{
    public Task<Result<SeasonResponse>> Handle(ChangeSeasonCommand request, CancellationToken cancellationToken) =>
        seasons.ChangeAsync(request.Id, "season.changed",
            (counted, now) => counted.Season.Change(request.Version, request.Content, counted.Approved, now), cancellationToken);
}

internal static class ChangeSeasonEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/{id:guid}",
                async (Guid id, SeasonReplacement body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ChangeSeasonCommand(id, body.Version, body.ToContent()), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<SeasonResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ChangeSeason")
            .WithTags("Admin");
}
