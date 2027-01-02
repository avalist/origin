using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Infrastructure;

internal sealed class BrandUpdates(EngagementDbContext context) : IBrandUpdates
{
    public Task<string?> FindTextAsync(Guid brandId, Guid updateId, CancellationToken cancellationToken) =>
        context.ExistingUpdates(brandId).Where(row => row.Id == updateId)
            .Select(row => (string?)row.Text).SingleOrDefaultAsync(cancellationToken);
}
