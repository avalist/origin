using FluentValidation;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.Shared;

/// <summary>What the requests of a brand about its updates share. The endpoint checks the right of the caller.</summary>
internal sealed class UpdateAccess(EngagementDbContext context, IBrandContext caller, IActorContext actor,
    IActivityGate gate, IVerifiedBrands brands, IShopAddresses addresses, IPublishedProducts products, TimeProvider time)
{
    public const string Path = "/brand/updates";

    public Guid BrandId => caller.BrandId;

    public Guid AccountId => actor.AccountId!.Value;

    /// <summary>For writing and editing. Reading and deleting work without it, so that a pause never traps a brand.</summary>
    public async Task<Result> CheckWritingAsync(CancellationToken cancellationToken)
    {
        var allowed = await gate.CheckAsync(Activity.PublicPublishing, BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;
        if (await brands.FindAsync(BrandId, cancellationToken) is null)
            return EngagementError.ScopeDenied();
        return await addresses.FindSlugAsync(BrandId, cancellationToken) is null
            ? EngagementError.AddressRequired()
            : Result.Success();
    }

    public async Task<bool> IsPublishedAsync(Guid productId, CancellationToken cancellationToken) =>
        (await products.FindAsync(BrandId, [productId], cancellationToken)).Count > 0;

    /// <summary>Never records the text.</summary>
    public void Audit(string action, BrandUpdate update) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("brand_user", AccountId.ToString()),
            new AuditTarget("update", update.Id.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", BrandId.ToString())
        }, time);
}

internal static class UpdateRules
{
    public static void UpdateText<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(BrandUpdate.IsText).WithErrorCode("update_text_invalid")
            .WithMessage($"Write 1 to {BrandUpdate.TextLength} characters.");
}
