using Microsoft.EntityFrameworkCore;

namespace Origin.Modules.Seller.Infrastructure.Persistence;

internal static class BrandLock
{
    /// <summary>
    /// Holds the brand until the current transaction ends, so that changes to its people run one after another.
    /// False if there is no such brand. Read what the change depends on only after this.
    /// </summary>
    public static async Task<bool> LockBrandAsync(
        this SellerDbContext context, Guid brandId, CancellationToken cancellationToken) =>
        (await context.Brands.FromSql($"SELECT * FROM seller.brands WHERE id = {brandId} FOR UPDATE")
            .AsNoTracking().ToListAsync(cancellationToken)).Count > 0;
}
