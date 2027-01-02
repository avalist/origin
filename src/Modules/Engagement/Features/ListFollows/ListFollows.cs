using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.ListFollows;

/// <summary>The brands that the consumer follows, the latest first.</summary>
internal sealed record ListFollowsQuery(int Page) : IQuery<Result<FollowsResponse>>;

/// <param name="PageCount">0 if there is nothing. A page after the last one is empty.</param>
internal sealed record FollowsResponse(IReadOnlyList<FollowItem> Items, int Total, int Page, int PageCount);

/// <param name="Brand">Null for whatever reason the brand is not shown.</param>
internal sealed record FollowItem(Guid BrandId, DateTimeOffset FollowedAt, FollowedBrand? Brand);

/// <param name="Slug">The address of the shop.</param>
/// <param name="HasPage">Whether the page of the shop can be opened.</param>
internal sealed record FollowedBrand(string Name, string Slug, bool HasPage);

internal sealed class ListFollowsValidator : AbstractValidator<ListFollowsQuery>
{
    public ListFollowsValidator() => RuleFor(query => query.Page).SavedPage();
}

internal sealed class ListFollowsHandler(
    EngagementDbContext context, IConsumerContext consumers, ShownBrands brands, IPublicStorefronts storefronts)
    : IQueryHandler<ListFollowsQuery, Result<FollowsResponse>>
{
    /// <summary>Small, because every brand on the page is asked for on its own.</summary>
    private const int Size = 12;

    public async Task<Result<FollowsResponse>> Handle(ListFollowsQuery request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        var own = context.Follows.AsNoTracking().Where(row => row.ConsumerId == consumerId);
        var total = await own.CountAsync(cancellationToken);
        var rows = await own.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.BrandId)
            .Page(request.Page, Size).ToListAsync(cancellationToken);
        var shown = await brands.FindAsync([.. rows.Select(row => row.BrandId)], cancellationToken);
        var items = new List<FollowItem>();
        foreach (var row in rows)
        {
            items.Add(new FollowItem(row.BrandId, row.CreatedAt, shown.TryGetValue(row.BrandId, out var brand)
                ? new FollowedBrand(brand.Name, brand.Slug, await storefronts.IsShownAsync(row.BrandId, cancellationToken))
                : null));
        }

        return new FollowsResponse(items, total, request.Page, SavedPages.CountOf(total, Size));
    }
}

internal sealed class ListFollowsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{SavedEndpoints.Path}/follows",
                async (ISender sender, CancellationToken cancellationToken, int page = 1) =>
                    (await sender.Send(new ListFollowsQuery(page), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireConsumer()
            .Produces<FollowsResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)
            .WithName("ListFollows")
            .WithTags(SavedEndpoints.Tag);
}
