using Origin.BuildingBlocks.Brands;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>The products and channels of some content that qualify now. Load it for each request and never keep it.</summary>
internal sealed record QualifiedReferences(
    IReadOnlyDictionary<Guid, PublishedProduct> Products, IReadOnlyDictionary<Guid, PublicBrandChannel> Channels)
{
    /// <summary>Nothing qualifies while the brand is null, because then it does not count.</summary>
    public static async Task<QualifiedReferences> LoadAsync(IPublishedProducts products, Guid brandId,
        VerifiedBrand? brand, StorefrontContent content, CancellationToken cancellationToken)
    {
        var ids = content.References().Where(reference => reference.Kind == StorefrontReference.Product)
            .Select(reference => reference.Id).Distinct().ToArray();
        var published = await products.FindAsync(brandId, ids, cancellationToken);
        return new(published.ToDictionary(product => product.Id),
            (brand?.Facts.Channels ?? []).ToDictionary(channel => channel.Id));
    }

    public bool Contains(StorefrontReference reference) => reference.Kind == StorefrontReference.Product
        ? Products.ContainsKey(reference.Id)
        : Channels.ContainsKey(reference.Id);
}
