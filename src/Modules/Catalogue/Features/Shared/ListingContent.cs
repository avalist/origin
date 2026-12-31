using Microsoft.EntityFrameworkCore;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary><c>Label</c> is the one at the time of the version, also if it was corrected later.</summary>
internal sealed record ListingTermResponse(Guid Id, string Field, string Label);

/// <summary>
/// <c>PriceThb</c> and <c>Availability</c> are what was published. <c>LivePriceThb</c> and <c>LiveAvailability</c> are what
/// counts now, and the same until the brand changes them.
/// </summary>
internal sealed record ListingVariantResponse(Guid Id, int Grams, Guid Format, Guid? Grind, string PriceThb,
    string Availability, string LivePriceThb, string LiveAvailability)
{
    public static ListingVariantResponse From(RevisionVariant row) => new(row.Id, row.Grams, row.Format, row.Grind,
        Thb.Format(row.Satang), row.Availability, Thb.Format(row.LiveSatang), row.LiveAvailability);
}

/// <summary>
/// What was published. <c>OffersVersion</c> is sent back with a change of the live values. <c>Terms</c> has every term
/// that it uses, so the tastes and tags are those with that field, and the IDs in the attributes and variants can be
/// looked up there.
/// </summary>
internal sealed record ListingContentResponse(
    ListingRevisionResponse Revision, string BrandName, string Category, string Title, string Description, string? Claims,
    string? Notes, AttributesV1 Attributes, Guid PrimaryTaste, ListingVariantResponse[] Variants,
    ListingTermResponse[] Terms, Guid[] ImageIds, Guid CoverImageId, int OffersVersion);

/// <summary>A term of one version. <c>Retired</c> is its state now, but the label is the one of the version.</summary>
internal sealed record ListedTerm
{
    public required Guid RevisionId { get; init; }
    public required bool Retired { get; init; }
    public required ListingTermResponse Term { get; init; }
}

/// <summary>Reads published versions. The caller decides who may see them.</summary>
internal static class ListingContent
{
    public static IQueryable<ListingRevision> RevisionsOf(this CatalogueDbContext context, Guid brandId, Guid productId) =>
        context.ListingRevisions.Where(row => row.BrandId == brandId && row.ProductId == productId);

    /// <summary>
    /// The version that decides whether the product is shown, or null if it was never published. A replaced version can
    /// be newer only in data from before products were published without an operator.
    /// </summary>
    public static Task<ListingRevision?> FindLatestAsync(
        this CatalogueDbContext context, Guid brandId, Guid productId, CancellationToken cancellationToken) =>
        context.LatestOf(brandId, productId).FirstOrDefaultAsync(cancellationToken);

    /// <summary>For the first row only.</summary>
    public static IQueryable<ListingRevision> LatestOf(this CatalogueDbContext context, Guid brandId, Guid productId) =>
        context.RevisionsOf(brandId, productId).Where(row => row.Status != RevisionStatus.Replaced)
            .OrderByDescending(row => row.Number);

    /// <summary>The terms of every version of a product.</summary>
    public static IQueryable<ListedTerm> TermsOf(this CatalogueDbContext context, Guid brandId, Guid productId) =>
        from used in context.Set<RevisionTerm>()
        join term in context.Terms on used.TermId equals term.Id
        join label in context.Set<TaxonomyTermRevision>()
            on new { used.TermId, Version = used.TermVersion } equals new { label.TermId, label.Version }
        where used.BrandId == brandId && used.ProductId == productId
        orderby term.Field, term.Code
        select new ListedTerm
        {
            RevisionId = used.RevisionId, Retired = term.Retired,
            Term = new ListingTermResponse(term.Id, term.Field, label.Label)
        };

    /// <summary>A version keeps its images after they leave the draft.</summary>
    public static IQueryable<ProductImage> ImagesOf(
        this CatalogueDbContext context, Guid brandId, Guid productId, Guid revisionId) =>
        from used in context.Set<RevisionImage>()
        join image in context.Images on new { used.BrandId, used.ProductId, used.ImageId }
            equals new { image.BrandId, image.ProductId, ImageId = image.Id }
        where used.BrandId == brandId && used.ProductId == productId && used.RevisionId == revisionId
        orderby used.Position
        select image;

    /// <summary>Null if the product has no such version.</summary>
    public static async Task<ListingContentResponse?> FindContentAsync(this CatalogueDbContext context, Guid brandId,
        Guid productId, Guid revisionId, CancellationToken cancellationToken)
    {
        // Only the first query reads what can change, so this needs no snapshot.
        var revision = await context.RevisionsOf(brandId, productId).AsNoTracking().Where(row => row.Id == revisionId)
            .Include(row => row.Variants).ThenInclude(row => row.Offer).Include(row => row.Images)
            .AsSingleQuery().SingleOrDefaultAsync(cancellationToken);
        if (revision is null)
            return null;
        var terms = await context.TermsOf(brandId, productId).Where(row => row.RevisionId == revisionId)
            .Select(row => row.Term).ToArrayAsync(cancellationToken);

        return new ListingContentResponse(
            ListingRevisionResponse.From(revision), revision.BrandName, revision.Category, revision.Title, revision.Description,
            revision.Claims, revision.Notes, revision.Attributes.Values, revision.PrimaryTaste,
            [.. revision.Variants.OrderBy(row => row.Id).Select(ListingVariantResponse.From)], terms,
            [.. revision.Images.OrderBy(row => row.Position).Select(row => row.ImageId)], revision.CoverImageId,
            revision.OffersVersion);
    }
}
