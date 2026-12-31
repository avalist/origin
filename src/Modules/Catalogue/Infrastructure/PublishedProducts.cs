using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.ProductImages;
using Origin.Modules.Catalogue.Features.Shared;

namespace Origin.Modules.Catalogue.Infrastructure;

internal sealed class PublishedProducts(CatalogueDbContext context, IVerifiedBrands brands, IRestrictions restrictions,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files) : IPublishedProducts
{
    public async Task<IReadOnlyList<PublishedProduct>> ListAsync(
        Guid brandId, int offset, int limit, CancellationToken cancellationToken)
    {
        var published = await PublishedAsync(brandId, cancellationToken);
        return await Describe(published).Skip(offset).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PublishedProduct>> FindAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];
        var published = await PublishedAsync(brandId, cancellationToken);
        return await Describe(published.Where(row => productIds.Contains(row.ProductId))).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<PublishedProductCard>> FindCardsAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];
        var published = await PublishedAsync(brandId, cancellationToken);
        var rows = await (
            from revision in published.Where(row => productIds.Contains(row.ProductId))
            join taste in context.Terms on revision.PrimaryTaste equals taste.Id
            select new
            {
                revision.ProductId, revision.Title, revision.Category, Taste = taste.Code, revision.CoverImageId,
                HasCover = revision.Images.Any(image => image.ImageId == revision.CoverImageId),
                Variants = revision.Variants.Select(variant => new { Variant = variant, variant.Offer }).ToList()
            }).AsSingleQuery().ToListAsync(cancellationToken);

        return
        [
            .. from row in rows
            let offer = CardOffer.Of(row.Variants.Select(item => new Offer(item.Variant.Id,
                item.Offer?.Satang ?? item.Variant.Satang, item.Offer?.Availability ?? item.Variant.Availability)))
            where offer is not null
            select new PublishedProductCard(row.ProductId, row.Title, row.Category, row.Taste,
                row.HasCover ? row.CoverImageId : null, offer.Availability,
                offer.LowestSatang is { } satang ? Thb.Format(satang) : null, offer.PricesDiffer)
        ];
    }

    public Task<string?> FindTitleAsync(Guid brandId, Guid productId, CancellationToken cancellationToken) =>
        context.LatestOf(brandId, productId).Select(row => (string?)row.Title).FirstOrDefaultAsync(cancellationToken);

    public async Task<Result<PublishedProductCover>> OpenCoverAsync(
        Guid brandId, Guid productId, CancellationToken cancellationToken)
    {
        var published = await PublishedAsync(brandId, cancellationToken);
        var cover = await (
            from revision in published
            join image in context.Images
                on new { revision.BrandId, revision.ProductId, Id = revision.CoverImageId }
                equals new { image.BrandId, image.ProductId, image.Id }
            where revision.ProductId == productId
            select new { image.ObjectKey, image.ContentType }).SingleOrDefaultAsync(cancellationToken);
        if (cover is null)
            return ImageErrors.Unknown;
        var opened = await files.OpenAsync(cover.ObjectKey, cancellationToken);
        return opened.Map(content => new PublishedProductCover(content, cover.ContentType));
    }

    /// <summary>At most one version of each product.</summary>
    private async Task<IQueryable<ListingRevision>> PublishedAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var categories = (await brands.FindAsync(brandId, cancellationToken))?.Facts.Categories ?? [];
        var restricted = await restrictions.FindAsync(brandId, cancellationToken);
        var (hidesAll, hidden) = (restricted.HidesAllProducts, restricted.HiddenProducts.ToArray());
        return context.ListingRevisions.AsNoTracking().Where(row => !hidesAll && row.BrandId == brandId
            && row.Status == RevisionStatus.Published && categories.Contains(row.Category)
            && !hidden.Contains(row.ProductId));
    }

    private IQueryable<PublishedProduct> Describe(IQueryable<ListingRevision> revisions) =>
        from revision in revisions
        join taste in context.Terms on revision.PrimaryTaste equals taste.Id
        orderby revision.Title, revision.ProductId
        select new PublishedProduct(revision.ProductId, revision.Id, revision.Title, revision.Category, taste.Code,
            revision.Images.Any(image => image.ImageId == revision.CoverImageId));
}
