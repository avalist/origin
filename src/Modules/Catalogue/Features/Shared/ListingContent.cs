using Microsoft.EntityFrameworkCore;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary><c>Label</c> is the one at submission, also if it was corrected later.</summary>
internal sealed record ListingTermResponse(Guid Id, string Field, string Label);

/// <summary>
/// What was submitted. <c>Terms</c> has every term that it uses, so the tastes and tags are those with that field, and
/// the IDs in the attributes and variants can be looked up there.
/// </summary>
internal sealed record ListingContentResponse(
    ListingRevisionResponse Revision, string BrandName, string Category, string Title, string Description, string? Claims,
    string? Notes, AttributesV1 Attributes, Guid PrimaryTaste, VariantResponse[] Variants, ListingTermResponse[] Terms,
    Guid[] ImageIds, Guid CoverImageId);

/// <summary>A term of one version. <c>Retired</c> is its state now, but the label is the one at submission.</summary>
internal sealed record SubmittedTerm
{
    public required Guid RevisionId { get; init; }
    public required bool Retired { get; init; }
    public required ListingTermResponse Term { get; init; }
}

/// <summary>Reads submitted versions. The caller decides who may see them.</summary>
internal static class ListingContent
{
    public static IQueryable<ListingRevision> RevisionsOf(this CatalogueDbContext context, Guid brandId, Guid productId) =>
        context.ListingRevisions.Where(row => row.BrandId == brandId && row.ProductId == productId);

    /// <summary>The terms of every version of a product.</summary>
    public static IQueryable<SubmittedTerm> SubmittedTermsOf(this CatalogueDbContext context, Guid brandId, Guid productId) =>
        from used in context.Set<RevisionTerm>()
        join term in context.Terms on used.TermId equals term.Id
        join label in context.Set<TaxonomyTermRevision>()
            on new { used.TermId, Version = used.TermVersion } equals new { label.TermId, label.Version }
        where used.BrandId == brandId && used.ProductId == productId
        orderby term.Field, term.Code
        select new SubmittedTerm
        {
            RevisionId = used.RevisionId, Retired = term.Retired,
            Term = new ListingTermResponse(term.Id, term.Field, label.Label)
        };

    /// <summary>A version keeps its images after they leave the draft.</summary>
    public static IQueryable<ProductImage> SubmittedImagesOf(
        this CatalogueDbContext context, Guid brandId, Guid productId, Guid revisionId) =>
        from used in context.Set<RevisionImage>()
        join image in context.Images on new { used.BrandId, used.ProductId, used.ImageId }
            equals new { image.BrandId, image.ProductId, ImageId = image.Id }
        where used.BrandId == brandId && used.ProductId == productId && used.RevisionId == revisionId
        orderby used.Position
        select image;

    /// <summary>Null if the product has no such version.</summary>
    public static async Task<ListingContentResponse?> FindContentAsync(this CatalogueDbContext context, Guid brandId,
        Guid productId, Guid revisionId, bool brandIsEligible, DateTimeOffset now, CancellationToken cancellationToken)
    {
        // The status and approval come from one query. The rest never changes, so it needs no snapshot.
        var revision = await context.RevisionsOf(brandId, productId).AsNoTracking().Where(row => row.Id == revisionId)
            .Include(row => row.Approval).Include(row => row.Variants).Include(row => row.Images)
            .AsSingleQuery().SingleOrDefaultAsync(cancellationToken);
        if (revision is null)
            return null;
        var terms = await context.SubmittedTermsOf(brandId, productId).Where(row => row.RevisionId == revisionId)
            .Select(row => row.Term).ToArrayAsync(cancellationToken);

        return new ListingContentResponse(
            RevisionRow.From(revision).ToResponse(now, brandIsEligible), revision.BrandName, revision.Category, revision.Title,
            revision.Description, revision.Claims, revision.Notes, revision.Attributes.Values, revision.PrimaryTaste,
            [.. revision.Variants.OrderBy(row => row.Id).Select(VariantResponse.From)], terms,
            [.. revision.Images.OrderBy(row => row.Position).Select(row => row.ImageId)], revision.CoverImageId);
    }
}
