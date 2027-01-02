using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Stages;

namespace Origin.Modules.Engagement.Features.Shared;

internal sealed record ShownBrand(string Name, string Slug);

/// <summary>
/// Whether a brand can be shown to a consumer now. Its storefront may be missing or hidden, and the brand may be
/// inactive. Ask for every request and never cache the answer.
/// </summary>
internal sealed class ShownBrands(IActivityGate gate, IShopAddresses addresses, IVerifiedBrands brands)
{
    /// <summary>Those of the brands that can be shown, by ID. It reads each brand, so ask for one page at most.</summary>
    public async Task<IReadOnlyDictionary<Guid, ShownBrand>> FindAsync(
        IReadOnlyCollection<Guid> brandIds, CancellationToken cancellationToken)
    {
        var shown = new Dictionary<Guid, ShownBrand>();
        if (brandIds.Count == 0)
            return shown;
        foreach (var id in await gate.FindAllowedAsync(Activity.PublicPublishing, brandIds, cancellationToken))
        {
            if (await addresses.FindSlugAsync(id, cancellationToken) is { } slug
                && await brands.FindAsync(id, cancellationToken) is { } brand)
                shown.Add(id, new ShownBrand(brand.Facts.PublicName, slug));
        }

        return shown;
    }
}
