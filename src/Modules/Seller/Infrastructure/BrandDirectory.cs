using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class BrandDirectory(SellerDbContext context) : IBrandDirectory
{
    public Task<bool> ExistsAsync(Guid brandId, CancellationToken cancellationToken) =>
        context.Brands.AnyAsync(brand => brand.Id == brandId, cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> FindNamesAsync(
        IReadOnlyCollection<Guid> brandIds, CancellationToken cancellationToken) =>
        await context.Brands.Where(brand => brandIds.Contains(brand.Id))
            .ToDictionaryAsync(brand => brand.Id, brand => brand.Name, cancellationToken);
}
