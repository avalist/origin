using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>
/// Admits a request to a brand endpoint. It needs the claims of a signed-in brand session, so it denies every other
/// caller.
/// </summary>
internal sealed class BrandAccessHandler(BrandContext brand) : AuthorizationHandler<BrandAccessAttribute>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, BrandAccessAttribute requirement)
    {
        if (!Guid.TryParse(context.User.FindFirst(BrandClaims.Account)?.Value, out var accountId))
            return;

        var cancellationToken = (context.Resource as HttpContext)?.RequestAborted ?? CancellationToken.None;
        var membership = await brand.FindAsync(accountId, cancellationToken);
        if (membership is null || (requirement.OwnerOnly && membership.Role != BrandRole.Owner))
            return;

        if (requirement.Right is { } right && (!membership.Rights.Contains(right)
                || (BrandRights.IsSensitive(right) && !context.User.HasClaim(claim => claim.Type == BrandClaims.Authenticator))))
            return;

        brand.Admitted = membership;
        context.Succeed(requirement);
    }
}
