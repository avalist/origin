using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.Shared;

internal sealed class ProductAccess(IBrandContext caller, IVerifiedBrands brands, IActivityGate gate,
    CatalogueDbContext context, IActorContext actor, TimeProvider time)
{
    public Guid BrandId => caller.BrandId;

    public static Error Forbidden() => Error.Forbidden("product_scope_denied", "This category is outside the approved scope.");

    public async Task<Result<string[]>> CategoriesAsync(CancellationToken cancellationToken)
    {
        var allowed = await gate.CheckAsync(Activity.BrandOnboarding, BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var brand = await brands.FindAsync(BrandId, cancellationToken);
        if (brand is null)
            return Forbidden();
        return brand.Facts.Categories.Where(category => TaxonomySchema.AllowsField(category, "format")).ToArray();
    }

    public async Task<Result<ProductDraft>> FindAsync(Guid id, CancellationToken cancellationToken, bool forUpdate = false)
    {
        var scope = await CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        // Serialize all writers before reading the version or changing dependent rows.
        var draft = forUpdate
            ? await context.Drafts.FromSql(
                $"SELECT * FROM catalogue.drafts WHERE brand_id = {BrandId} AND product_id = {id} FOR UPDATE")
                .SingleOrDefaultAsync(cancellationToken)
            : await context.Drafts.SingleOrDefaultAsync(
                row => row.BrandId == BrandId && row.ProductId == id, cancellationToken);
        if (draft is null)
            return Error.NotFound("product_unknown", "This draft was not found.");
        if (!categories.Contains(draft.Attributes.Category))
            return Forbidden();
        return draft;
    }

    /// <summary>
    /// Locks a draft that may change now. Everything that changes a draft or its images starts here, because both stay
    /// as they are while a submitted version waits.
    /// </summary>
    public async Task<Result<ProductDraft>> FindEditableAsync(Guid id, CancellationToken cancellationToken)
    {
        var found = await FindAsync(id, cancellationToken, forUpdate: true);
        if (found.IsSuccess && await Revisions(id).AnyAsync(row => row.Status == RevisionStatus.Submitted, cancellationToken))
            return ListingError.Waiting();
        return found;
    }

    /// <summary>The versions of a product of the caller's brand.</summary>
    public IQueryable<ListingRevision> Revisions(Guid productId) =>
        context.ListingRevisions.Where(row => row.BrandId == BrandId && row.ProductId == productId);

    public Task<ListingReviewResponse?> FindLatestReviewAsync(Guid productId, CancellationToken cancellationToken) =>
        Revisions(productId).OrderByDescending(row => row.Number)
            .Select(row => new ListingReviewResponse(row.Id, row.Number, row.Status, row.DecisionReason))
            .FirstOrDefaultAsync(cancellationToken);

    public async Task LoadSectionsAsync(ProductDraft draft, CancellationToken cancellationToken)
    {
        var entry = context.Entry(draft);
        await entry.Collection(row => row.Variants).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Tastes).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Tags).LoadAsync(cancellationToken);
        await entry.Collection(row => row.Images).Query().Where(row => row.State == ImageState.Active)
            .LoadAsync(cancellationToken);
    }

    public void Record(ProductDraft draft, string action)
    {
        draft.Advance(time.GetUtcNow());
        Audit(action, new AuditTarget("product", draft.ProductId.ToString()));
    }

    public void Audit(string action, AuditTarget target) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()),
            target, AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", BrandId.ToString())
        }, time);
}

internal sealed record VariantResponse(Guid Id, int Grams, Guid Format, Guid? Grind, string PriceThb, string Availability)
{
    public static VariantResponse From(ProductVariant row) =>
        new(row.Id, row.Grams, row.Format, row.Grind, ToThb(row.Satang), row.Availability);

    public static VariantResponse From(RevisionVariant row) =>
        new(row.Id, row.Grams, row.Format, row.Grind, ToThb(row.Satang), row.Availability);

    private static string ToThb(long satang) => (satang / 100m).ToString("F2", CultureInfo.InvariantCulture);
}

/// <summary>
/// <c>Review</c> is the latest submitted version, if there is one. While it waits, <c>CanEdit</c> is false.
/// </summary>
internal sealed record DraftResponse(Guid Id, int Version, string Category, string Title, string? Description,
    string? Claims, AttributesV1 Attributes, VariantResponse[] Variants, string? Availability,
    Guid[] Tastes, Guid? PrimaryTaste, Guid[] Tags, string? Notes,
    Guid[] ImageIds, Guid? CoverImageId, string[] Missing, TaxonomyTermResponse[] RetiredTerms,
    ListingReviewResponse? Review, bool CanEdit, bool CanSubmit)
{
    public static DraftResponse From(ProductDraft draft, IEnumerable<TaxonomyTerm> terms, ListingReviewResponse? review)
    {
        var retired = terms.Where(term => term.Retired).ToArray();
        var missing = draft.Missing(retired);
        var waits = review?.Status == RevisionStatus.Submitted;
        return new(draft.ProductId, draft.Version, draft.Attributes.Category, draft.Title, draft.Description,
            draft.Claims, draft.Attributes.Values, [.. draft.Variants.OrderBy(row => row.Id).Select(VariantResponse.From)],
            ProductVariant.DeriveAvailability(draft.Variants.Select(row => row.Availability)),
            [.. draft.Tastes.Select(row => row.TermId).Order()], draft.PrimaryTaste,
            [.. draft.Tags.Select(row => row.TermId).Order()], draft.Notes,
            [.. draft.Images.OrderBy(row => row.Position).Select(row => row.Id)], draft.CoverImageId,
            missing, [.. retired.Select(TaxonomyTermResponse.From)], review, !waits, !waits && missing.Length == 0);
    }
}
