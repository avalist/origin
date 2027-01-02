using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Engagement.Domain;

namespace Origin.Modules.Engagement.Infrastructure.Persistence;

internal sealed class EngagementDbContext(DbContextOptions<EngagementDbContext> options) : DbContext(options)
{
    internal const string Schema = "engagement";

    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Follow> Follows => Set<Follow>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        modelBuilder.Entity<Favorite>(favorite =>
        {
            favorite.ToTable("favorites");
            favorite.HasKey(row => new { row.ConsumerId, row.ProductId });
            favorite.HasIndex(row => new { row.ConsumerId, row.CreatedAt, row.ProductId });
        });

        modelBuilder.Entity<Follow>(follow =>
        {
            follow.ToTable("follows");
            follow.HasKey(row => new { row.ConsumerId, row.BrandId });
        });
    }
}
