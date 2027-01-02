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

namespace Origin.Modules.Engagement.Features.ListFavorites;

/// <summary>The consumer's own favorites, the latest first.</summary>
internal sealed record ListFavoritesQuery(int Page) : IQuery<Result<FavoritesResponse>>;

/// <param name="PageCount">0 if there is nothing. A page after the last one is empty.</param>
internal sealed record FavoritesResponse(IReadOnlyList<FavoriteItem> Items, int Total, int Page, int PageCount);

/// <param name="Card">The product as it is now, or null for whatever reason it is not shown.</param>
internal sealed record FavoriteItem(Guid ProductId, DateTimeOffset SavedAt, DiscoveredProductCard? Card);

internal sealed class ListFavoritesValidator : AbstractValidator<ListFavoritesQuery>
{
    public ListFavoritesValidator() => RuleFor(query => query.Page).SavedPage();
}

internal sealed class ListFavoritesHandler(
    EngagementDbContext context, IConsumerContext consumers, IDiscoverableProducts products)
    : IQueryHandler<ListFavoritesQuery, Result<FavoritesResponse>>
{
    private const int Size = 24;

    public async Task<Result<FavoritesResponse>> Handle(ListFavoritesQuery request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        var own = context.Favorites.AsNoTracking().Where(row => row.ConsumerId == consumerId);
        var total = await own.CountAsync(cancellationToken);
        var rows = await own.OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.ProductId)
            .Page(request.Page, Size).ToListAsync(cancellationToken);
        var cards = (await products.FindCardsAsync([.. rows.Select(row => row.ProductId)], cancellationToken))
            .ToDictionary(card => card.Id);
        return new FavoritesResponse(
            [.. rows.Select(row => new FavoriteItem(row.ProductId, row.CreatedAt, cards.GetValueOrDefault(row.ProductId)))],
            total, request.Page, SavedPages.CountOf(total, Size));
    }
}

internal sealed class ListFavoritesEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{SavedEndpoints.Path}/favorites",
                async (ISender sender, CancellationToken cancellationToken, int page = 1) =>
                    (await sender.Send(new ListFavoritesQuery(page), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireConsumer()
            .Produces<FavoritesResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)
            .WithName("ListFavorites")
            .WithTags(SavedEndpoints.Tag);
}
