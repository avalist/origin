using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Infrastructure;

namespace Origin.Modules.Seller.Features.GetShopAddress;

internal sealed record GetShopAddressQuery : IQuery<ShopAddressResponse>;

/// <summary>
/// <c>Slug</c> is null until the owner chooses it. <c>Url</c> is the public address of the shop, and null without a slug.
/// <c>Origin</c> is what comes before the slug, and null if the address of the storefront is not set.
/// <c>CanChoose</c> says whether the caller can choose the slug now.
/// </summary>
internal sealed record ShopAddressResponse(string? Slug, string? Url, string? Origin, bool CanChoose);

internal sealed class GetShopAddressQueryHandler(
    IShopAddresses addresses, IVerifiedBrands brands, IActivityGate activities, StorefrontSite site, IBrandContext caller)
    : IQueryHandler<GetShopAddressQuery, ShopAddressResponse>
{
    public async Task<ShopAddressResponse> Handle(GetShopAddressQuery request, CancellationToken cancellationToken)
    {
        if (await addresses.FindSlugAsync(caller.BrandId, cancellationToken) is { } slug)
            return new(slug, site.ShopLink(slug), site.Origin, CanChoose: false);

        var canChoose = caller.Role == BrandRole.Owner
            && await brands.FindAsync(caller.BrandId, cancellationToken) is not null
            && (await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken)).IsSuccess;
        return new(null, null, site.Origin, canChoose);
    }
}

internal sealed class GetShopAddressEndpoint : IEndpoint
{
    public const string Path = "/brand/shop-address";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(Path,
                async (ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(new GetShopAddressQuery(), cancellationToken)))
            .RequireBrandRight(BrandRights.StorefrontManage)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("GetShopAddress")
            .WithTags("Brand");
}
