using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.Content.Infrastructure;

internal sealed class ContentDbContext(DbContextOptions<ContentDbContext> options) : DbContext(options)
{
    internal const string Schema = "content";

    public DbSet<Storefront> Storefronts => Set<Storefront>();
    public DbSet<StorefrontVersion> Versions => Set<StorefrontVersion>();
    public DbSet<VersionImage> VersionImages => Set<VersionImage>();
    public DbSet<StorefrontImage> Images => Set<StorefrontImage>();
    public DbSet<Publication> Publications => Set<Publication>();

    /// <summary>
    /// Creates the storefront of a brand if it has none, and locks it. Everything that changes a storefront or its
    /// images starts here, in a transaction.
    /// </summary>
    public async Task<Storefront> LockStorefrontAsync(Guid brandId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await Database.ExecuteSqlAsync($"""
            INSERT INTO content.storefronts (brand_id, version, publication_generation, updated_at)
            VALUES ({brandId}, 0, 0, {now}) ON CONFLICT DO NOTHING
            """, cancellationToken);
        return await Storefronts.FromSql($"SELECT * FROM content.storefronts WHERE brand_id = {brandId} FOR UPDATE")
            .SingleAsync(cancellationToken);
    }

    /// <summary>The migration also takes away the right to change versions.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        modelBuilder.Entity<Storefront>(storefront =>
        {
            storefront.ToTable("storefronts");
            storefront.HasKey(row => row.BrandId);
            storefront.Property(row => row.BrandId).ValueGeneratedNever();
            storefront.Property(row => row.Version).IsConcurrencyToken();
            storefront.HasOne<StorefrontVersion>().WithMany()
                .HasForeignKey(row => new { row.BrandId, row.CurrentVersionId }).OnDelete(DeleteBehavior.Restrict);
            storefront.HasOne<Publication>().WithMany()
                .HasForeignKey(row => new { row.BrandId, row.AcknowledgedPublicationId }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StorefrontVersion>(version =>
        {
            version.ToTable("storefront_versions");
            version.HasKey(row => new { row.BrandId, row.Id });
            // The storefront refers to its versions. A key back to it would make a loop, which nothing needs.
            version.Property(row => row.Content).HasColumnType("jsonb");
            version.Property(row => row.ContentHash).HasMaxLength(64);
            version.HasIndex(row => new { row.BrandId, row.Number }).IsUnique();
            version.HasIndex(row => new { row.BrandId, row.SaveId }).IsUnique();
        });

        modelBuilder.Entity<VersionImage>(use =>
        {
            use.ToTable("version_images");
            use.HasKey(row => new { row.BrandId, row.VersionId, row.ImageId });
            use.HasOne<StorefrontVersion>().WithMany().HasForeignKey(row => new { row.BrandId, row.VersionId })
                .OnDelete(DeleteBehavior.Restrict);
            use.HasOne<StorefrontImage>().WithMany().HasForeignKey(row => new { row.BrandId, row.ImageId })
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<StorefrontImage>(image =>
        {
            image.ToTable("images");
            image.HasKey(row => new { row.BrandId, row.Id });
            image.Property(row => row.ObjectKey).HasMaxLength(64);
            image.Property(row => row.ContentType).HasMaxLength(64);
            image.Property(row => row.State).HasConversion<string>().HasMaxLength(16).IsConcurrencyToken();
        });

        modelBuilder.Entity<Publication>(publication =>
        {
            publication.ToTable("publications", table => table.HasCheckConstraint("ck_publications_status",
                "status IN ('pending', 'acknowledged', 'superseded', 'failed')"));
            publication.HasKey(row => new { row.BrandId, row.Id });
            publication.HasOne<StorefrontVersion>().WithMany().HasForeignKey(row => new { row.BrandId, row.VersionId })
                .OnDelete(DeleteBehavior.Restrict);
            publication.Property(row => row.Status).HasMaxLength(16).IsConcurrencyToken();
            publication.Property(row => row.FailureCode).HasMaxLength(64);
            publication.HasIndex(row => new { row.BrandId, row.Generation }).IsUnique();
            publication.HasIndex(row => row.BrandId).IsUnique().HasFilter("status = 'pending'");
        });
    }
}
