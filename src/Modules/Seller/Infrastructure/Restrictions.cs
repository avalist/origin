using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class Restrictions(SellerDbContext context, BrandInactivity inactivity, TimeProvider time) : IRestrictions
{
    public async Task<BrandRestrictions> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var hidden = await context.EnforcementActions.Where(EnforcementAction.IsActive)
            .Where(row => row.BrandId == brandId && row.Target != EnforcementTarget.Brand)
            .Select(row => new { row.Target, row.ProductId, row.UpdateId }).ToListAsync(cancellationToken);
        var lastActiveOn = await context.Brands.Where(row => row.Id == brandId)
            .Select(row => row.LastActiveOn).SingleOrDefaultAsync(cancellationToken);
        return new(
            hidden.Exists(row => row.Target == EnforcementTarget.Storefront),
            inactivity.IsInactive(lastActiveOn, time.GetUtcNow()),
            hidden.Select(row => row.ProductId).OfType<Guid>().ToHashSet(),
            hidden.Select(row => row.UpdateId).OfType<Guid>().ToHashSet());
    }
}
