using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class DiscoverableBrands(SellerDbContext context, BrandInactivity inactivity, TimeProvider time)
    : IDiscoverableBrands
{
    public async Task<IReadOnlyList<DiscoverableBrand>> ListAsync(CancellationToken cancellationToken)
    {
        var approved = await (
            from row in context.ApprovedAndShown()
            join brand in context.Brands on row.Approval.BrandId equals brand.Id
            where brand.Slug != null
            select new { brand.Id, brand.Slug, brand.LastActiveOn, row.Submission.PublicName, row.Submission.Categories })
            .ToListAsync(cancellationToken);
        var hidden = (await context.EnforcementActions.Where(EnforcementAction.IsActive)
            .Where(row => row.Target == EnforcementTarget.Product || row.Target == EnforcementTarget.Update)
            .Select(row => new { row.BrandId, row.ProductId, row.UpdateId }).ToListAsync(cancellationToken))
            .ToLookup(row => row.BrandId);

        var now = time.GetUtcNow();
        // A version cannot be submitted without a public name.
        return
        [
            .. from row in approved
            where !inactivity.IsInactive(row.LastActiveOn, now)
            select new DiscoverableBrand(row.Id, row.Slug!, row.PublicName!, row.Categories,
                hidden[row.Id].Select(action => action.ProductId).OfType<Guid>().ToHashSet(),
                hidden[row.Id].Select(action => action.UpdateId).OfType<Guid>().ToHashSet())
        ];
    }
}
