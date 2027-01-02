using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.PublicShop;

/// <summary>
/// Where a link in the contact part leads now: the stored address of the channel, or back to the shop page if the link
/// is no longer allowed. It takes IDs only, so nobody can use it to send people elsewhere.
/// </summary>
internal sealed record VisitShopChannel(string Slug, Guid ChannelId) : IQuery<Result<string>>;

internal sealed class VisitShopChannelHandler(
    IShopAddresses addresses, PublicStorefronts storefronts, IConsumerContext consumers, IMarketingCounts counts)
    : IQueryHandler<VisitShopChannel, Result<string>>
{
    public async Task<Result<string>> Handle(VisitShopChannel request, CancellationToken cancellationToken)
    {
        if (await addresses.FindBrandAsync(request.Slug, cancellationToken) is not { } brandId)
            return PublicPageError.Unknown();

        var shown = await storefronts.FindAsync(brandId, cancellationToken);
        var isOnThePage = shown?.Content.Blocks.Any(block => block.ChannelIds?.Contains(request.ChannelId) == true);
        if (isOnThePage != true
            || shown?.Brand.Channels.FirstOrDefault(row => row.Id == request.ChannelId) is not { } channel)
        {
            // Also if the storefront is hidden. The page then says what it says to everyone. The slug is the stored
            // one, because it was found by an exact comparison.
            return $"/{request.Slug}?channel=closed";
        }

        await counts.ClickedOutAsync(brandId, productId: null, await consumers.FindIdAsync(cancellationToken));
        return channel.Address;
    }
}

internal static class VisitShopChannelEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/shops/{slug}/channels/{channelId:guid}/visit",
                async (string slug, Guid channelId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new VisitShopChannel(slug, channelId), cancellationToken))
                        .ToHttpResult(address => TypedResults.Redirect(address)))
            .AllowAnonymous()
            .Produces(StatusCodes.Status302Found)
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("VisitShopChannel")
            .WithTags("Public");
}
