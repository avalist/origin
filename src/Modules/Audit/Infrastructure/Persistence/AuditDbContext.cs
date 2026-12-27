using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;

namespace Origin.Modules.Audit.Infrastructure.Persistence;

internal sealed class AuditDbContext(DbContextOptions<AuditDbContext> options) : DbContext(options)
{
    internal const string Schema = AuditingExtensions.Schema;

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.HasDefaultSchema(Schema).MapAuditRecords(excludeFromMigrations: false);
}