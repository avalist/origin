using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Infrastructure;

/// <summary>What the products of one brand and those of all brands share, so that a change affects both.</summary>
internal static class PublishedVersions
{
    /// <summary>
    /// The published versions in these categories of these brands, without the hidden products. At most one version of
    /// each product. The caller decides which brands count.
    /// </summary>
    public static IQueryable<ListingRevision> PublishedIn(this CatalogueDbContext context,
        IEnumerable<(Guid BrandId, string Category)> scope, IEnumerable<Guid> hiddenProducts)
    {
        var pairs = scope.Distinct().ToList();
        var (brands, categories) = (pairs.Select(pair => pair.BrandId).ToArray(), pairs.Select(pair => pair.Category).ToArray());
        var hidden = hiddenProducts.ToArray();
        var approved = context.Database.SqlQuery<ApprovedCategory>(
            $"SELECT brand_id, category FROM unnest({brands}, {categories}) AS approved (brand_id, category)");
        return context.ListingRevisions.AsNoTracking().Where(row => row.Status == RevisionStatus.Published
            && approved.Any(pair => pair.BrandId == row.BrandId && pair.Category == row.Category)
            && !hidden.Contains(row.ProductId));
    }

    /// <summary>
    /// The cards of these versions, with the live values from the same query. Leaves out products whose sizes are all
    /// discontinued. In no particular order.
    /// </summary>
    public static async Task<IReadOnlyList<(Guid BrandId, PublishedProductCard Card)>> FindCardsAsync(
        this CatalogueDbContext context, IQueryable<ListingRevision> revisions, CancellationToken cancellationToken)
    {
        var rows = await (
            from revision in revisions
            join taste in context.Terms on revision.PrimaryTaste equals taste.Id
            select new
            {
                revision.BrandId, revision.ProductId, revision.Title, revision.Category, Taste = taste.Code,
                revision.CoverImageId, HasCover = revision.Images.Any(image => image.ImageId == revision.CoverImageId),
                Variants = revision.Variants.Select(variant => new { Variant = variant, variant.Offer }).ToList()
            }).AsSingleQuery().ToListAsync(cancellationToken);

        return
        [
            .. from row in rows
            let offer = CardOffer.Of(row.Variants.Select(item => new Offer(item.Variant.Id,
                item.Offer?.Satang ?? item.Variant.Satang, item.Offer?.Availability ?? item.Variant.Availability)))
            where offer is not null
            select (row.BrandId, new PublishedProductCard(row.ProductId, row.Title, row.Category, row.Taste,
                row.HasCover ? row.CoverImageId : null, offer.Availability,
                offer.LowestSatang is { } satang ? Thb.Format(satang) : null, offer.PricesDiffer))
        ];
    }

    private sealed record ApprovedCategory(Guid BrandId, string Category);
}
