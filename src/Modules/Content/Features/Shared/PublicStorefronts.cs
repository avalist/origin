using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>A storefront that anyone may see now.</summary>
/// <param name="Content">The acknowledged version, without the blocks that the brand hides.</param>
internal sealed record ShownStorefront(string Slug, PublicBrandFacts Brand, StorefrontContent Content);

/// <summary>The one check for the shop page, its images and its links out, so that they cannot differ.</summary>
internal sealed class PublicStorefronts(IActivityGate gate, IShopAddresses addresses, IVerifiedBrands brands,
    IRestrictions restrictions, StorefrontReader reader) : IPublicStorefronts
{
    public async Task<bool> IsShownAsync(Guid brandId, CancellationToken cancellationToken) =>
        await FindAsync(brandId, cancellationToken) is not null;

    /// <summary>Null for whatever reason the storefront may not be shown.</summary>
    public async Task<ShownStorefront?> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, brandId, cancellationToken)).IsFailure
            || await addresses.FindSlugAsync(brandId, cancellationToken) is not { } slug
            || await brands.FindAsync(brandId, cancellationToken) is not { } brand
            || (await restrictions.FindAsync(brandId, cancellationToken)).HidesStorefront)
            return null;

        var read = await reader.ReadAcknowledgedAsync(brandId, cancellationToken);
        return read.TryGetValue(out var storefront) ? new(slug, brand.Facts, storefront.Content.Shown()) : null;
    }
}
