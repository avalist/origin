using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.ReadSeasons;

/// <summary>All seasons, latest first day first.</summary>
internal sealed record ListSeasonsQuery : IQuery<Result<IReadOnlyList<SeasonResponse>>>;

internal sealed record GetSeasonQuery(Guid Id) : IQuery<Result<SeasonResponse>>;

internal sealed class ReadSeasonsHandler(CampaignsDbContext context, TimeProvider time)
    : IQueryHandler<ListSeasonsQuery, Result<IReadOnlyList<SeasonResponse>>>,
        IQueryHandler<GetSeasonQuery, Result<SeasonResponse>>
{
    public async Task<Result<IReadOnlyList<SeasonResponse>>> Handle(
        ListSeasonsQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var seasons = await context.Seasons.AsNoTracking().OrderByDescending(row => row.FirstDay).ToListAsync(cancellationToken);
        return Result<IReadOnlyList<SeasonResponse>>.Success(
            [.. (await context.CountAsync(seasons, cancellationToken)).Select(row => SeasonResponse.From(row, now))]);
    }

    public async Task<Result<SeasonResponse>> Handle(GetSeasonQuery request, CancellationToken cancellationToken) =>
        await context.ReadSeasonAsync(request.Id, cancellationToken) is { } season
            ? SeasonResponse.From(await context.CountAsync(season, cancellationToken), time.GetUtcNow())
            : SeasonError.Unknown();
}

internal static class ReadSeasonsEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListSeasonsQuery(), cancellationToken))
                    .ToHttpResult(seasons => TypedResults.Ok(seasons)))
            .Produces<IReadOnlyList<SeasonResponse>>()
            .WithName("ListSeasons")
            .WithTags("Admin");

        endpoints.MapGet("/{id:guid}", async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetSeasonQuery(id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<SeasonResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetSeason")
            .WithTags("Admin");
    }
}
