using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.PublicShop;

/// <summary>The shop page for anyone. Each answer counts as one view.</summary>
internal sealed record GetPublicShopQuery(string Slug) : IQuery<Result<PublicShopResponse>>;

/// <param name="Blocks">In the order of the page.</param>
internal sealed record PublicShopResponse(
    Guid BrandId, string Slug, PublicSeller Seller, StorefrontTheme Theme, IReadOnlyList<PublicShopBlock> Blocks);

/// <summary>
/// A block of any type. Fields that its type does not have are null. <c>Products</c> and <c>Channels</c> are empty if
/// none of those in the block counts now.
/// </summary>
internal sealed record PublicShopBlock(Guid Id, string Type, string? Heading, string? Text, Guid? ImageId,
    string? ImageAlt, IReadOnlyList<GalleryImage>? Images, IReadOnlyList<PublishedProductCard>? Products,
    IReadOnlyList<PublicChannelLink>? Channels);

internal sealed class GetPublicShopHandler(IShopAddresses addresses, PublicStorefronts storefronts,
    IPublishedProducts products, IConsumerContext consumers, IMarketingCounts counts)
    : IQueryHandler<GetPublicShopQuery, Result<PublicShopResponse>>
{
    public async Task<Result<PublicShopResponse>> Handle(GetPublicShopQuery request, CancellationToken cancellationToken)
    {
        if (await addresses.FindBrandAsync(request.Slug, cancellationToken) is not { } brandId
            || await storefronts.FindAsync(brandId, cancellationToken) is not { } shown)
            return PublicPageError.Unknown();

        var blocks = shown.Content.Blocks.Where(block => block.IsComplete()).ToList();
        var chosen = blocks.SelectMany(block => block.ProductIds ?? []).Distinct().ToArray();
        var cards = (await products.FindCardsAsync(brandId, chosen, cancellationToken)).ToDictionary(card => card.Id);
        var channels = shown.Brand.Channels.ToDictionary(channel => channel.Id, PublicChannelLink.From);
        var response = new PublicShopResponse(brandId, shown.Slug, PublicSeller.From(shown.Brand), shown.Content.Theme,
            [
                .. blocks.Select(block => new PublicShopBlock(block.Id, block.Type, block.Heading, block.Text,
                    block.ImageId, block.ImageAlt, block.Images, StorefrontPage.Resolve(block.ProductIds, cards),
                    StorefrontPage.Resolve(block.ChannelIds, channels)))
            ]);
        await counts.ViewedAsync(brandId, productId: null, await consumers.FindIdAsync(cancellationToken));
        return response;
    }
}

internal static class GetPublicShopEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/shops/{slug}", async (string slug, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetPublicShopQuery(slug), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<PublicShopResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetPublicShop")
            .WithTags("Public");
}
