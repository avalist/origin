using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Campaigns.Infrastructure;

internal sealed class CampaignsDbContextFactory : IDesignTimeDbContextFactory<CampaignsDbContext>
{
    public CampaignsDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<CampaignsDbContext>("Host=localhost;Database=businessdb", CampaignsDbContext.Schema));
}
