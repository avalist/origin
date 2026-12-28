using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Persistence;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

internal sealed class ReferenceDbContext(DbContextOptions<ReferenceDbContext> options) : DbContext(options)
{
    internal const string Schema = "reference";

    public DbSet<Item> Items => Set<Item>();

    public DbSet<BrandNote> BrandNotes => Set<BrandNote>();

    public static ReferenceDbContext Create(string connectionString) =>
        new(ModuleDatabase.CreateOptions<ReferenceDbContext>(connectionString, Schema));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.Entity<Item>(item =>
        {
            item.ToTable("items", table => table.HasCheckConstraint("ck_items_quantity", "quantity >= 0"));
            item.Property(row => row.Name).HasMaxLength(100);
            item.HasIndex(row => row.Name).IsUnique();
            item.Property<uint>("Version").IsRowVersion();
        });
        modelBuilder.Entity<BrandNote>(note =>
        {
            note.ToTable("brand_notes");
            note.HasKey(row => new { row.BrandId, row.Id });
            note.Property(row => row.Id).ValueGeneratedNever();
            note.Property(row => row.Text).HasMaxLength(100);
        });
    }
}

internal sealed class ReferenceDbContextFactory : IDesignTimeDbContextFactory<ReferenceDbContext>
{
    public ReferenceDbContext CreateDbContext(string[] args) => ReferenceDbContext.Create("Host=localhost;Database=businessdb");
}
