using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class ShopAddresses(SellerDbContext context) : IShopAddresses
{
    public Task<Guid?> FindBrandAsync(string slug, CancellationToken cancellationToken) =>
        context.Brands.Where(row => row.Slug == slug).Select(row => (Guid?)row.Id).SingleOrDefaultAsync(cancellationToken);

    public Task<string?> FindSlugAsync(Guid brandId, CancellationToken cancellationToken) =>
        context.Brands.Where(row => row.Id == brandId).Select(row => row.Slug).SingleOrDefaultAsync(cancellationToken);
}
