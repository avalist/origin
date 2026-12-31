using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class Restrictions(SellerDbContext context) : IRestrictions
{
    public async Task<BrandRestrictions> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var hidden = await context.EnforcementActions.Where(EnforcementAction.IsActive)
            .Where(row => row.BrandId == brandId && row.Target != EnforcementTarget.Brand)
            .Select(row => new { row.Target, row.ProductId }).ToListAsync(cancellationToken);
        return new(
            hidden.Exists(row => row.Target == EnforcementTarget.Storefront),
            hidden.Select(row => row.ProductId).OfType<Guid>().ToHashSet());
    }
}
