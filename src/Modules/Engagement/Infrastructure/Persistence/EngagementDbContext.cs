using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Engagement.Domain;

namespace Origin.Modules.Engagement.Infrastructure.Persistence;

internal sealed class EngagementDbContext(DbContextOptions<EngagementDbContext> options) : DbContext(options)
{
    internal const string Schema = "engagement";

    public DbSet<Favorite> Favorites => Set<Favorite>();
    public DbSet<Follow> Follows => Set<Follow>();
    public DbSet<BrandUpdate> Updates => Set<BrandUpdate>();

    /// <summary>What the brand wrote and did not delete. Operators may hide some of it.</summary>
    public IQueryable<BrandUpdate> ExistingUpdates(params Guid[] brandIds) =>
        Updates.AsNoTracking().Where(row => brandIds.Contains(row.BrandId) && row.DeletedAt == null);

    /// <summary>How many the brand wrote on this day in Bangkok, also those that it deleted.</summary>
    public Task<int> CountUpdatesOfDayAsync(Guid brandId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var start = BrandUpdate.StartOfDay(now);
        return Updates.CountAsync(row => row.BrandId == brandId && row.PublishedAt >= start, cancellationToken);
    }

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

        modelBuilder.Entity<BrandUpdate>(update =>
        {
            update.ToTable("updates");
            update.Property(row => row.Id).ValueGeneratedNever();
            update.Property(row => row.Text).HasMaxLength(BrandUpdate.TextLength);
            update.Property(row => row.Version).IsConcurrencyToken();
            update.HasIndex(row => new { row.BrandId, row.PublishedAt, row.Id });
        });
    }
}
