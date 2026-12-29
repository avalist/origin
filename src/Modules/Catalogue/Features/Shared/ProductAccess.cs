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

    public async Task<Result<ProductDraft>> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var scope = await CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        var draft = await context.Drafts.SingleOrDefaultAsync(row => row.BrandId == BrandId && row.ProductId == id,
            cancellationToken);
        if (draft is null)
            return Error.NotFound("product_unknown", "This draft was not found.");
        if (!categories.Contains(draft.Attributes.Category))
            return Forbidden();
        return draft;
    }

    public void Record(ProductDraft draft, string action)
    {
        draft.Advance(time.GetUtcNow());
        context.AppendAudit(new AuditEntry(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()),
            new AuditTarget("product", draft.ProductId.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", BrandId.ToString())
        }, time);
    }
}

internal sealed record DraftResponse(Guid Id, int Version, string Category, string Title, string? Description,
    string? Claims, AttributesV1 Attributes, string[] Missing, TaxonomyTermResponse[] RetiredTerms, bool CanEdit)
{
    public static DraftResponse From(ProductDraft draft, IEnumerable<TaxonomyTerm> terms)
    {
        var retired = terms.Where(term => term.Retired).Select(TaxonomyTermResponse.From).ToArray();
        return new(draft.ProductId, draft.Version, draft.Attributes.Category, draft.Title, draft.Description,
            draft.Claims, draft.Attributes.Values, [.. draft.Missing(), .. retired.Select(term => term.Field)], retired, true);
    }
}
