using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.ProductImages;

namespace Origin.Modules.Catalogue.Infrastructure;

internal sealed class ApprovedProducts(CatalogueDbContext context, IVerifiedBrands brands, TimeProvider time,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files) : IApprovedProducts
{
    public async Task<IReadOnlyList<ApprovedProduct>> ListAsync(
        Guid brandId, int offset, int limit, CancellationToken cancellationToken)
    {
        var counting = await CountingAsync(brandId, cancellationToken);
        return await Describe(counting).Skip(offset).Take(limit).ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovedProduct>> FindAsync(
        Guid brandId, IReadOnlyCollection<Guid> productIds, CancellationToken cancellationToken)
    {
        if (productIds.Count == 0)
            return [];
        var counting = await CountingAsync(brandId, cancellationToken);
        return await Describe(counting.Where(row => productIds.Contains(row.ProductId))).ToListAsync(cancellationToken);
    }

    public async Task<Result<ApprovedProductCover>> OpenCoverAsync(
        Guid brandId, Guid productId, CancellationToken cancellationToken)
    {
        var counting = await CountingAsync(brandId, cancellationToken);
        var cover = await (
            from revision in counting
            join image in context.Images
                on new { revision.BrandId, revision.ProductId, Id = revision.CoverImageId }
                equals new { image.BrandId, image.ProductId, image.Id }
            where revision.ProductId == productId
            select new { image.ObjectKey, image.ContentType }).SingleOrDefaultAsync(cancellationToken);
        if (cover is null)
            return ImageErrors.Unknown;
        var opened = await files.OpenAsync(cover.ObjectKey, cancellationToken);
        return opened.Map(content => new ApprovedProductCover(content, cover.ContentType));
    }

    /// <summary>The newest version of each product whose approval counts. Several can count at the same time.</summary>
    private async Task<IQueryable<ListingRevision>> CountingAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var categories = (await brands.FindAsync(brandId, cancellationToken))?.Facts.Categories ?? [];
        var now = time.GetUtcNow();
        var counting = context.ListingRevisions.AsNoTracking().Where(row => row.BrandId == brandId
            && categories.Contains(row.Category)
            && row.Approval != null && row.Approval.EndedAt == null && row.Approval.ValidUntil > now);
        return counting.Where(row => !counting.Any(later => later.ProductId == row.ProductId && later.Number > row.Number));
    }

    private IQueryable<ApprovedProduct> Describe(IQueryable<ListingRevision> revisions) =>
        from revision in revisions
        join taste in context.Terms on revision.PrimaryTaste equals taste.Id
        orderby revision.Title, revision.ProductId
        select new ApprovedProduct(revision.ProductId, revision.Id, revision.Title, revision.Category, taste.Code,
            revision.Images.Any(image => image.ImageId == revision.CoverImageId));
}
