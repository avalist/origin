using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Audit.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. Adding a migration does not connect to the database.</summary>
internal sealed class AuditDbContextFactory : IDesignTimeDbContextFactory<AuditDbContext>
{
    public AuditDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<AuditDbContext>("Host=localhost;Database=businessdb", AuditDbContext.Schema));
}