using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.ChangeFavorite;

internal sealed record AddFavoriteCommand(Guid ProductId) : ICommand<Result>;

/// <summary>It always works, also for a product that is hidden or was never saved.</summary>
internal sealed record RemoveFavoriteCommand(Guid ProductId) : ICommand<Result>;

internal sealed class AddFavoriteHandler(EngagementDbContext context, IConsumerContext consumers,
    IDiscoverableProducts products, IActivityGate gate, IMarketingCounts counts, TimeProvider time)
    : ICommandHandler<AddFavoriteCommand, Result>
{
    public async Task<Result> Handle(AddFavoriteCommand request, CancellationToken cancellationToken)
    {
        var (consumerId, productId) = (await consumers.GetIdAsync(cancellationToken), request.ProductId);
        if (await products.FindCardsAsync([productId], cancellationToken) is not [var card])
            return PublicPageError.Unknown();
        var allowed = await gate.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed;
        // Without this product, so that saving one again still changes nothing at the limit. Requests at the same moment
        // can go a little over it, which does no harm.
        if (await context.Favorites.CountAsync(
                row => row.ConsumerId == consumerId && row.ProductId != productId, cancellationToken) >= Favorite.Limit)
            return EngagementError.SavedLimit();

        var isNew = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO engagement.favorites (consumer_id, product_id, brand_id, created_at)
            VALUES ({consumerId}, {productId}, {card.BrandId}, {time.GetUtcNow()}) ON CONFLICT DO NOTHING
            """, cancellationToken) == 1;
        if (isNew)
            await counts.FavoritedAsync(card.BrandId, productId, consumerId);
        return Result.Success();
    }
}

internal sealed class RemoveFavoriteHandler(EngagementDbContext context, IConsumerContext consumers)
    : ICommandHandler<RemoveFavoriteCommand, Result>
{
    public async Task<Result> Handle(RemoveFavoriteCommand request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        await context.Favorites.Where(row => row.ConsumerId == consumerId && row.ProductId == request.ProductId)
            .ExecuteDeleteAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChangeFavoriteEndpoints : IEndpoint
{
    private const string Path = $"{SavedEndpoints.Path}/favorites/{{productId:guid}}";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut(Path, async (Guid productId, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new AddFavoriteCommand(productId), cancellationToken)).ToHttpResult(TypedResults.NoContent))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("AddFavorite")
            .WithTags(SavedEndpoints.Tag);
        endpoints.MapDelete(Path, async (Guid productId, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new RemoveFavoriteCommand(productId), cancellationToken)).ToHttpResult(TypedResults.NoContent))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("RemoveFavorite")
            .WithTags(SavedEndpoints.Tag);
    }
}
