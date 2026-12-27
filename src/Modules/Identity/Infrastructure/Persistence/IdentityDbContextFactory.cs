using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Identity.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. Adding a migration does not connect to the database.</summary>
internal sealed class IdentityDbContextFactory : IDesignTimeDbContextFactory<IdentityDbContext>
{
    public IdentityDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<IdentityDbContext>("Host=localhost;Database=businessdb", IdentityDbContext.Schema));
}
