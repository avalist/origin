using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>What every storefront request needs besides the right of the caller, which the endpoint checks.</summary>
internal sealed class StorefrontAccess(IBrandContext caller, IVerifiedBrands brands, IRestrictions restrictions,
    IActivityGate gate)
{
    public Guid BrandId => caller.BrandId;

    public Task<Result<VerifiedBrand>> CheckAsync(CancellationToken cancellationToken) =>
        CheckAsync(Activity.BrandOnboarding, cancellationToken);

    /// <summary>For a request to publish, which needs another activity than the rest.</summary>
    public Task<Result<VerifiedBrand>> CheckPublishingAsync(CancellationToken cancellationToken) =>
        CheckAsync(Activity.PublicPublishing, cancellationToken);

    /// <summary>Whether an operator hides the storefront. The brand can still edit and publish it.</summary>
    public async Task<bool> IsRestrictedAsync(CancellationToken cancellationToken) =>
        (await restrictions.FindAsync(BrandId, cancellationToken)).HidesStorefront;

    private async Task<Result<VerifiedBrand>> CheckAsync(Activity activity, CancellationToken cancellationToken)
    {
        var allowed = await gate.CheckAsync(activity, BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        return await brands.FindAsync(BrandId, cancellationToken) is { } brand ? brand : ContentError.ScopeDenied();
    }
}
