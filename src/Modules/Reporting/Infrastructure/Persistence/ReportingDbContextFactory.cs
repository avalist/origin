using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;

namespace Origin.Modules.Reporting.Infrastructure.Persistence;

/// <summary>Used only by <c>dotnet ef</c>. Adding a migration does not connect to the database.</summary>
internal sealed class ReportingDbContextFactory : IDesignTimeDbContextFactory<ReportingDbContext>
{
    public ReportingDbContext CreateDbContext(string[] args) =>
        new(ModuleDatabase.CreateOptions<ReportingDbContext>("Host=localhost;Database=businessdb", ReportingDbContext.Schema));
}
