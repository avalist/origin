using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Catalogue.Infrastructure;

internal sealed class CatalogueDbContextFactory : IDesignTimeDbContextFactory<CatalogueDbContext>
{
    public CatalogueDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<CatalogueDbContext>("Host=localhost;Database=businessdb", CatalogueDbContext.Schema));
}
