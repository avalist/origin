using System.Security.Claims;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetAccess;

/// <summary>
/// <c>IsInactive</c> says that all products are hidden because nobody signed in for a long time.
/// </summary>
internal sealed record AccessBrand(Guid Id, string Name, bool IsInactive);

/// <summary>The caller's brand, role and rights. Without a brand, the first two are null and there are no rights.</summary>
internal sealed record AccessResponse(AccessBrand? Brand, string? Role, IReadOnlyList<string> Rights);

internal sealed record GetAccessQuery(Guid AccountId) : IQuery<AccessResponse>;

internal sealed class GetAccessQueryHandler(
    BrandContext brandContext, SellerDbContext context, BrandInactivity inactivity, TimeProvider time)
    : IQueryHandler<GetAccessQuery, AccessResponse>
{
    public async Task<AccessResponse> Handle(GetAccessQuery request, CancellationToken cancellationToken)
    {
        var membership = await brandContext.FindAsync(request.AccountId, cancellationToken);
        if (membership is null)
            return new(null, null, []);

        var brand = await context.Brands
            .Where(row => row.Id == membership.BrandId)
            .Select(row => new { row.Id, row.Name, row.LastActiveOn })
            .SingleAsync(cancellationToken);
        var role = membership.Role == BrandRole.Owner ? BrandRoles.Owner : BrandRoles.Staff;
        return new(
            new(brand.Id, brand.Name, inactivity.IsInactive(brand.LastActiveOn, time.GetUtcNow())), role, membership.Rights);
    }
}

/// <summary>Needs only an active brand session, because an account without a brand asks it too.</summary>
internal sealed class GetAccessEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/brand/access",
                async (ClaimsPrincipal user, ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(
                        new GetAccessQuery(Guid.Parse(user.FindFirstValue(BrandClaims.Account)!)), cancellationToken)))
            .ProducesProblems(StatusCodes.Status401Unauthorized)
            .WithName("GetBrandAccess")
            .WithTags("Brand");
}
