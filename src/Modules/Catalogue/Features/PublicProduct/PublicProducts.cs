using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.PublicProduct;

/// <summary>A product that anyone may see now.</summary>
/// <param name="PrimaryTaste">The code of the taste.</param>
/// <param name="Content">Of the published version, with the live values beside it.</param>
internal sealed record ShownProduct(PublicBrandFacts Brand, string PrimaryTaste, ListingContentResponse Content)
{
    /// <summary>Where it can be bought now. Empty unless at least one size is available.</summary>
    public IReadOnlyList<PublicBrandChannel> Channels { get; } =
        Content.Variants.Any(size => size.LiveAvailability == "available") ? Brand.Channels : [];

    private readonly Dictionary<Guid, string> _labels = Content.Terms.ToDictionary(term => term.Id, term => term.Label);

    /// <summary>The label of a term at the time of the version.</summary>
    public string LabelOf(Guid termId) => _labels[termId];
}

/// <summary>The one check for the product page and its links out, so that they cannot differ.</summary>
internal sealed class PublicProducts(
    CatalogueDbContext context, IActivityGate gate, IVerifiedBrands brands, IPublishedProducts products)
{
    /// <summary>Null for whatever reason the product may not be shown. The storefront of the brand does not matter.</summary>
    public async Task<ShownProduct?> FindAsync(Guid brandId, Guid productId, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, brandId, cancellationToken)).IsFailure
            || await brands.FindAsync(brandId, cancellationToken) is not { } brand
            || await products.FindAsync(brandId, [productId], cancellationToken) is not [var product])
            return null;

        // Exactly the version that was found to count, also if another one is published meanwhile.
        var content = await context.FindContentAsync(brandId, productId, product.RevisionId, cancellationToken);
        return content is null ? null : new(brand.Facts, product.PrimaryTaste, content);
    }
}
