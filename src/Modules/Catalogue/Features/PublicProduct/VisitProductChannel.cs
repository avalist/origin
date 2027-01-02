using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Catalogue.Features.PublicProduct;

/// <summary>
/// Where a link to buy leads now: the stored address of the channel, or back to the product page if the link is no
/// longer allowed. It takes IDs only, so nobody can use it to send people elsewhere.
/// </summary>
internal sealed record VisitProductChannel(string Slug, Guid ProductId, Guid ChannelId) : IQuery<Result<string>>;

internal sealed class VisitProductChannelHandler(
    IShopAddresses addresses, PublicProducts products, IConsumerContext consumers, IMarketingCounts counts)
    : IQueryHandler<VisitProductChannel, Result<string>>
{
    public async Task<Result<string>> Handle(VisitProductChannel request, CancellationToken cancellationToken)
    {
        if (await addresses.FindBrandAsync(request.Slug, cancellationToken) is not { } brandId)
            return PublicPageError.Unknown();

        var shown = await products.FindAsync(brandId, request.ProductId, cancellationToken);
        if (shown?.Channels.FirstOrDefault(channel => channel.Id == request.ChannelId) is not { } channel)
        {
            // Also if the product is hidden. The page then says what it says to everyone. The slug is the stored one,
            // because it was found by an exact comparison.
            return $"/{request.Slug}/products/{request.ProductId}?channel=closed";
        }

        await counts.ClickedOutAsync(brandId, request.ProductId, await consumers.FindIdAsync(cancellationToken));
        return channel.Address;
    }
}

internal static class VisitProductChannelEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/shops/{slug}/products/{productId:guid}/channels/{channelId:guid}/visit",
                async (string slug, Guid productId, Guid channelId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new VisitProductChannel(slug, productId, channelId), cancellationToken))
                        .ToHttpResult(address => TypedResults.Redirect(address)))
            .AllowAnonymous()
            .Produces(StatusCodes.Status302Found)
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("VisitProductChannel")
            .WithTags("Public");
}
