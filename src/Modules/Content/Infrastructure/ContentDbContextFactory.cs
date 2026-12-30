using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Content.Infrastructure;

internal sealed class ContentDbContextFactory : IDesignTimeDbContextFactory<ContentDbContext>
{
    public ContentDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<ContentDbContext>("Host=localhost;Database=businessdb", ContentDbContext.Schema));
}
