using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Reporting.Domain;

namespace Origin.Modules.Reporting.Infrastructure.Persistence;

internal sealed class ReportingDbContext(DbContextOptions<ReportingDbContext> options) : DbContext(options)
{
    internal const string Schema = "reporting";

    public DbSet<DailyCount> DailyCounts => Set<DailyCount>();
    public DbSet<EngagementPair> Pairs => Set<EngagementPair>();
    public DbSet<EngagementMonth> Months => Set<EngagementMonth>();
    public DbSet<FinalMonth> FinalMonths => Set<FinalMonth>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        modelBuilder.Entity<DailyCount>(count =>
        {
            count.ToTable("daily_counts");
            count.HasKey(row => new { row.BrandId, row.Day, row.ProductId, row.Type, row.SignedIn });
            count.Property(row => row.Type).HasMaxLength(32);
        });

        modelBuilder.Entity<EngagementPair>(pair =>
        {
            pair.ToTable("pairs");
            pair.HasKey(row => new { row.Month, row.BrandId, row.AccountId });
        });

        modelBuilder.Entity<EngagementMonth>(month =>
        {
            month.ToTable("months");
            month.HasKey(row => row.Month);
            month.Property(row => row.Month).ValueGeneratedNever();
        });

        modelBuilder.Entity<FinalMonth>(month =>
        {
            month.ToTable("final_months");
            month.HasKey(row => new { row.Month, row.BrandId });
        });
    }
}
