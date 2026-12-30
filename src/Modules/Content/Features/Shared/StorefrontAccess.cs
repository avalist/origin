using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Features.Shared;

/// <summary>What every storefront request needs besides the right of the caller, which the endpoint checks.</summary>
internal sealed class StorefrontAccess(IBrandContext caller, IVerifiedBrands brands, IActivityGate gate)
{
    public Guid BrandId => caller.BrandId;

    public async Task<Result<VerifiedBrand>> CheckAsync(CancellationToken cancellationToken)
    {
        var allowed = await gate.CheckAsync(Activity.BrandOnboarding, BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        return await brands.FindAsync(BrandId, cancellationToken) is { } brand ? brand : ContentError.ScopeDenied();
    }
}
