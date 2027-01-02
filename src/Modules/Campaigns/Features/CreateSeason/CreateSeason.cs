using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Features.Shared;

namespace Origin.Modules.Campaigns.Features.CreateSeason;

/// <summary>All fields are needed. Days are those of Bangkok.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record CreateSeasonCommand(
    string? Name = null, string? Text = null, DateOnly? FirstDay = null, DateOnly? LastDay = null,
    DateOnly? LastRequestDay = null, int? ProductLimit = null) : ICommand<Result<SeasonResponse>>, ISeasonContentInput;

internal sealed class CreateSeasonHandler(SeasonStore seasons)
    : ICommandHandler<CreateSeasonCommand, Result<SeasonResponse>>
{
    public Task<Result<SeasonResponse>> Handle(CreateSeasonCommand request, CancellationToken cancellationToken) =>
        seasons.CreateAsync(request.ToContent(), cancellationToken);
}

internal static class CreateSeasonEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("", async (CreateSeasonCommand command, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken))
                    .ToHttpResult(season => TypedResults.Created((string?)null, season)))
            .Produces<SeasonResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict)
            .WithName("CreateSeason")
            .WithTags("Admin");
}
