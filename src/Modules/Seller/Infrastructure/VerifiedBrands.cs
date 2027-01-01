using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class VerifiedBrands(SellerDbContext context) : IVerifiedBrands
{
    public async Task<VerifiedBrand?> FindAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var found = await context.ApprovedAndShown()
            .SingleOrDefaultAsync(row => row.Approval.BrandId == brandId, cancellationToken);
        if (found is null)
            return null;

        var channels = await context.CurrentChannels(brandId).Where(Channel.IsLive)
            .Select(row => new PublicBrandChannel(row.Id, row.Type, row.Address)).ToListAsync(cancellationToken);

        // A version cannot be submitted without the parts that are not checked for null here.
        var (row, valid) = (found.Submission, found.Approval);
        return new(
            new PublicBrandFacts(row.PublicName!, row.LegalName!, row.Categories, row.Roles, row.District!, row.Province!,
                row.FullAddressIsPublic ? new(row.AddressLine!, row.Subdistrict!, row.PostalCode!) : null,
                row.PublicEmail, row.PublicPhone, valid.StartedAt, channels));
    }
}
