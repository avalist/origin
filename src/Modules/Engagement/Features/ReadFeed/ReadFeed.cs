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
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.ReadFeed;

/// <summary>What the brands that the consumer follows did in the last 90 days, the latest first.</summary>
internal sealed record ReadFeedQuery(string? Before) : IQuery<Result<FeedResponse>>;

/// <param name="Next">Send it as <c>before</c> for older ones. Null if there are none.</param>
/// <param name="FollowsAny">Whether the consumer follows a brand, also if it is not shown now.</param>
internal sealed record FeedResponse(IReadOnlyList<FeedItem> Items, string? Next, bool FollowsAny);

/// <param name="Kind"><c>release</c>, <c>restock</c> or <c>update</c>.</param>
/// <param name="OccurredAt">It never changes, also if an update is edited.</param>
/// <param name="Slug">The address of the shop.</param>
/// <param name="Card">The product as it is now. Null for an update that names none, or one that is not shown.</param>
/// <param name="Text">Plain text that can have line breaks. Only an update has it.</param>
/// <param name="IsEdited">Whether the brand changed the update after publishing it.</param>
internal sealed record FeedItem(string Kind, Guid Id, DateTimeOffset OccurredAt, string BrandName, string Slug,
    DiscoveredProductCard? Card, string? Text, bool IsEdited);

internal sealed class ReadFeedValidator : AbstractValidator<ReadFeedQuery>
{
    public ReadFeedValidator() => RuleFor(query => query.Before).Cursor();
}

/// <summary>Reads everything for each request and stores nothing, so that what is hidden is gone at once.</summary>
internal sealed class ReadFeedHandler(EngagementDbContext context, IConsumerContext consumers, IDiscoverableBrands brands,
    IActivityGate gate, IDiscoverableProducts products, TimeProvider time)
    : IQueryHandler<ReadFeedQuery, Result<FeedResponse>>
{
    private const int Days = 90;

    public async Task<Result<FeedResponse>> Handle(ReadFeedQuery request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        var followed = await context.Follows.Where(row => row.ConsumerId == consumerId)
            .Select(row => row.BrandId).ToListAsync(cancellationToken);
        if (followed.Count == 0)
            return new FeedResponse([], null, FollowsAny: false);

        var shown = await FindShownAsync(followed, cancellationToken);
        var (since, before) = (time.GetUtcNow().AddDays(-Days), UpdatePages.ReadCursor(request.Before));
        var news = await products.ListNewsAsync(
            [.. shown.Keys], since, before, UpdatePages.Size + 1, cancellationToken);
        var hidden = shown.Values.SelectMany(brand => brand.HiddenUpdates).ToArray();
        var updates = await context.ExistingUpdates([.. shown.Keys])
            .Where(row => row.PublishedAt >= since && !hidden.Contains(row.Id))
            .LatestBefore(before).ToListAsync(cancellationToken);

        var found = news.Select(row => (Item: new FeedItem(row.Kind, row.Id, row.OccurredAt, row.Card.BrandName,
                row.Card.Slug, row.Card, null, IsEdited: false), Names: (Guid?)null))
            .Concat(updates.Select(row => (Item: new FeedItem("update", row.Id, row.PublishedAt,
                shown[row.BrandId].PublicName, shown[row.BrandId].Slug, null, row.Text, row.EditedAt is not null),
                Names: row.ProductId)))
            .OrderByDescending(row => row.Item.OccurredAt).ThenByDescending(row => row.Item.Id).ToList();
        var page = found.Take(UpdatePages.Size).ToList();
        var cards = (await products.FindCardsAsync(
                [.. page.Select(row => row.Names).OfType<Guid>().Distinct()], cancellationToken))
            .ToDictionary(card => card.Id);

        return new FeedResponse(
            [.. page.Select(row => row.Names is { } id ? row.Item with { Card = cards.GetValueOrDefault(id) } : row.Item)],
            found.Count > page.Count ? new PageCursor(page[^1].Item.OccurredAt, page[^1].Item.Id).Write() : null,
            FollowsAny: true);
    }

    private async Task<Dictionary<Guid, DiscoverableBrand>> FindShownAsync(
        List<Guid> followed, CancellationToken cancellationToken)
    {
        var active = (await brands.ListAsync(cancellationToken)).IntersectBy(followed, brand => brand.Id).ToList();
        var allowed = await gate.FindAllowedAsync(
            Activity.PublicPublishing, [.. active.Select(brand => brand.Id)], cancellationToken);
        return active.Where(brand => allowed.Contains(brand.Id)).ToDictionary(brand => brand.Id);
    }
}

internal sealed class ReadFeedEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{SavedEndpoints.Path}/feed",
                async (string? before, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ReadFeedQuery(before), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireConsumer()
            .Produces<FeedResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized)
            .WithName("ReadFeed")
            .WithTags(SavedEndpoints.Tag);
}
