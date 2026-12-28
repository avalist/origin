using Microsoft.EntityFrameworkCore;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>
/// <c>OwnerState</c> is <c>none</c>, <c>invited</c>, <c>expired</c> or <c>active</c>. A brand with an owner stays
/// <c>active</c> while another one is invited.
/// </summary>
internal sealed record BrandResponse(
    Guid Id, string Name, IReadOnlyList<string> Categories, string OwnerState, DateTimeOffset CreatedAt, int Version);

internal static class BrandResponses
{
    public const string Path = "/admin/brands";

    public static async Task<IReadOnlyList<BrandResponse>> ToResponsesAsync(
        this SellerDbContext context, IReadOnlyList<Brand> brands, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var ids = brands.Select(brand => brand.Id).ToList();
        var owned = await context.Memberships
            .Where(row => ids.Contains(row.BrandId) && row.Role == BrandRoles.Owner && row.EndedAt == null)
            .Select(row => row.BrandId).ToListAsync(cancellationToken);
        var invited = await context.Invitations
            .Where(row => ids.Contains(row.BrandId) && row.Role == BrandRoles.Owner && row.Status == InvitationStatus.Pending)
            .ToDictionaryAsync(row => row.BrandId, row => row.ExpiresAt, cancellationToken);

        return [.. brands.Select(brand => new BrandResponse(
            brand.Id, brand.Name, brand.Categories, OwnerState(brand.Id), brand.CreatedAt, brand.Version))];

        string OwnerState(Guid brandId)
        {
            if (owned.Contains(brandId))
                return "active";
            if (!invited.TryGetValue(brandId, out var expiresAt))
                return "none";
            return expiresAt > now ? "invited" : "expired";
        }
    }
}
