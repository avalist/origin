using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.Campaigns.Infrastructure;

internal sealed class CampaignsDbContext(DbContextOptions<CampaignsDbContext> options) : DbContext(options)
{
    internal const string Schema = "campaigns";

    /// <summary>Keeps two seasons from sharing a day. EF Core cannot describe it, so only the migration has it.</summary>
    internal const string SeasonDays = "ex_seasons_days";

    /// <summary>Lets a brand have one request for each season, apart from those that ended without being shown.</summary>
    internal const string OneForEachSeason = "ix_campaigns_brand_season";

    public DbSet<Campaign> Campaigns => Set<Campaign>();
    public DbSet<CampaignDecision> Decisions => Set<CampaignDecision>();
    public DbSet<Season> Seasons => Set<Season>();

    /// <summary>
    /// Everything that changes a season starts here, in a transaction. The lock lets brands still refer to the season, so
    /// that a new request never waits for an operator.
    /// </summary>
    public Task<Season?> LockSeasonAsync(Guid id, CancellationToken cancellationToken) =>
        Seasons.FromSql($"SELECT * FROM campaigns.seasons WHERE id = {id} FOR NO KEY UPDATE")
            .SingleOrDefaultAsync(cancellationToken);

    /// <summary>A copy of the season that a campaign joins. Null without an ID, or if it does not exist.</summary>
    public async Task<Season?> ReadSeasonAsync(Guid? id, CancellationToken cancellationToken) =>
        id is null ? null : await Seasons.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);

    /// <summary>Copies of the seasons that these campaigns join.</summary>
    public async Task<IReadOnlyDictionary<Guid, Season>> ReadSeasonsAsync(
        IEnumerable<Campaign> campaigns, CancellationToken cancellationToken)
    {
        var ids = campaigns.Select(row => row.SeasonId).OfType<Guid>().Distinct().ToList();
        return ids.Count == 0 ? new Dictionary<Guid, Season>()
            : await Seasons.AsNoTracking().Where(row => ids.Contains(row.Id)).ToDictionaryAsync(row => row.Id, cancellationToken);
    }

    /// <summary>Counts the requests of these seasons now. Lock a season before, if the number decides something.</summary>
    public async Task<IReadOnlyList<CountedSeason>> CountAsync(
        IReadOnlyCollection<Season> seasons, CancellationToken cancellationToken)
    {
        var ids = seasons.Select(row => (Guid?)row.Id).ToList();
        var counts = await Campaigns
            .Where(row => ids.Contains(row.SeasonId)
                && (row.Status == CampaignStatus.Submitted || row.Status == CampaignStatus.Approved))
            .GroupBy(row => new { row.SeasonId, row.Status })
            .Select(same => new { same.Key.SeasonId, same.Key.Status, Count = same.Count() })
            .ToListAsync(cancellationToken);
        return [.. seasons.Select(row => new CountedSeason(
            row, Find(row.Id, CampaignStatus.Submitted), Find(row.Id, CampaignStatus.Approved)))];

        int Find(Guid id, string status) => counts.FirstOrDefault(row => row.SeasonId == id && row.Status == status)?.Count ?? 0;
    }

    public async Task<CountedSeason> CountAsync(Season season, CancellationToken cancellationToken) =>
        (await CountAsync([season], cancellationToken))[0];

    /// <summary>A copy to check before the lock. Null for a campaign of another brand.</summary>
    public Task<Campaign?> ReadAsync(Guid brandId, Guid id, CancellationToken cancellationToken) =>
        Campaigns.AsNoTracking().Include(row => row.Products)
            .SingleOrDefaultAsync(row => row.BrandId == brandId && row.Id == id, cancellationToken);

    /// <summary>A copy for an operator. Null also for a request that was never sent.</summary>
    public async Task<Campaign?> ReadSentAsync(Guid brandId, Guid id, CancellationToken cancellationToken) =>
        await ReadAsync(brandId, id, cancellationToken) is { FirstSentAt: not null } campaign ? campaign : null;

    /// <summary>Everything that changes one campaign starts here, in a transaction.</summary>
    public async Task<Campaign?> LockAsync(Guid brandId, Guid id, CancellationToken cancellationToken)
    {
        var campaign = await Campaigns
            .FromSql($"SELECT * FROM campaigns.campaigns WHERE brand_id = {brandId} AND id = {id} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (campaign is not null)
            await Entry(campaign).Collection(row => row.Products).LoadAsync(cancellationToken);
        return campaign;
    }

    /// <summary>
    /// Locks every campaign of the brand, always in the same order. Read them afterwards and not with the lock: only a
    /// later statement sees what those before it in the queue saved.
    /// </summary>
    public Task LockAllAsync(Guid brandId, CancellationToken cancellationToken) =>
        Database.ExecuteSqlAsync(
            $"SELECT id FROM campaigns.campaigns WHERE brand_id = {brandId} ORDER BY id FOR UPDATE", cancellationToken);

    /// <summary>How many campaigns count towards the limit of the brand.</summary>
    public async Task<int> CountOpenAsync(Guid brandId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var today = CampaignSettings.DayOf(now);
        var candidates = await Campaigns.AsNoTracking()
            .Where(row => row.BrandId == brandId && (row.Status == CampaignStatus.Submitted
                || (row.Status == CampaignStatus.Approved && row.FirstDay > today.AddDays(-CampaignType.LongestPeriod))))
            .ToListAsync(cancellationToken);
        return candidates.Count(row => row.IsOpen(now));
    }

    /// <summary>Copies of the approved campaigns of all brands that have this day.</summary>
    public async Task<IReadOnlyList<Campaign>> ListRunningAsync(DateOnly day, CancellationToken cancellationToken)
    {
        var earliest = day.AddDays(1 - CampaignType.LongestPeriod);
        var candidates = await Campaigns.AsNoTracking().Include(row => row.Products)
            .Where(row => row.Status == CampaignStatus.Approved && row.FirstDay >= earliest && row.FirstDay <= day)
            .ToListAsync(cancellationToken);
        return [.. candidates.Where(row => row.IsRunningOn(day))];
    }

    /// <summary>Copies of the approved campaigns of all brands that are not over.</summary>
    public Task<IReadOnlyList<Campaign>> ListNotOverAsync(DateTimeOffset now, CancellationToken cancellationToken) =>
        ListNotOverAsync(Campaigns, now, cancellationToken);

    /// <summary>Copies of the approved campaigns with this product that are not over.</summary>
    public Task<IReadOnlyList<Campaign>> ListNotOverAsync(
        Guid brandId, Guid productId, DateTimeOffset now, CancellationToken cancellationToken) =>
        ListNotOverAsync(
            Campaigns.Where(row => row.BrandId == brandId && row.Products.Any(product => product.ProductId == productId)),
            now, cancellationToken);

    private static async Task<IReadOnlyList<Campaign>> ListNotOverAsync(
        IQueryable<Campaign> campaigns, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var earliest = CampaignSettings.DayOf(now).AddDays(1 - CampaignType.LongestPeriod);
        var candidates = await campaigns.AsNoTracking().Include(row => row.Products)
            .Where(row => row.Status == CampaignStatus.Approved && row.FirstDay >= earliest)
            .ToListAsync(cancellationToken);
        return [.. candidates.Where(row => row.IsApprovedAndNotOver(now))];
    }

    /// <summary>
    /// Approved campaigns of other brands that can have a day between these two, without those of a season, which share no
    /// place. Names no brand.
    /// </summary>
    public Task<List<Booking>> FindBookingsOfOthersAsync(
        Guid brandId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        var earliest = from.AddDays(1 - CampaignType.LongestPeriod);
        var featured = CampaignType.FeaturedProduct.Code;
        return (
            from campaign in Campaigns
            where campaign.BrandId != brandId && campaign.Status == CampaignStatus.Approved && campaign.SeasonId == null
                && campaign.FirstDay >= earliest && campaign.FirstDay <= to
            let taste = campaign.Type == featured ? campaign.Products.Select(row => row.Taste).FirstOrDefault() : null
            group campaign by new { campaign.Type, Taste = taste, campaign.FirstDay, campaign.Days } into same
            select new Booking(same.Key.Type, same.Key.Taste, same.Key.FirstDay!.Value, same.Key.Days!.Value, same.Count()))
            .ToListAsync(cancellationToken);
    }

    /// <summary>The migration also takes away the right to change decisions.</summary>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        modelBuilder.Entity<Campaign>(campaign =>
        {
            campaign.ToTable("campaigns", table =>
            {
                table.HasCheckConstraint("ck_campaigns_type",
                    "type IN ('product_launch', 'featured_product', 'brand_spotlight', 'seasonal_collection')");
                table.HasCheckConstraint("ck_campaigns_season", "(type = 'seasonal_collection') = (season_id IS NOT NULL)");
                table.HasCheckConstraint("ck_campaigns_status",
                    "status IN ('draft', 'submitted', 'returned', 'taken_back', 'approved', 'refused', 'cancelled', 'stopped')");
            });
            campaign.HasKey(row => new { row.BrandId, row.Id });
            campaign.Property(row => row.Type).HasMaxLength(32);
            campaign.Property(row => row.Status).HasMaxLength(16);
            campaign.Property(row => row.Version).IsConcurrencyToken();
            campaign.Property(row => row.Text).HasMaxLength(CampaignContent.MaxText);
            campaign.Property(row => row.ImageAlt).HasMaxLength(300);
            campaign.HasMany(row => row.Products).WithOne().HasForeignKey(row => new { row.BrandId, row.CampaignId })
                .OnDelete(DeleteBehavior.Cascade);
            campaign.HasIndex(row => new { row.Status, row.FirstDay });
            campaign.HasOne<Season>().WithMany().HasForeignKey(row => row.SeasonId).OnDelete(DeleteBehavior.Restrict);
            campaign.HasIndex(row => new { row.BrandId, row.SeasonId }).IsUnique().HasDatabaseName(OneForEachSeason)
                .HasFilter("status NOT IN ('refused', 'cancelled', 'stopped')");
        });

        modelBuilder.Entity<Season>(season =>
        {
            season.ToTable("seasons", table =>
                table.HasCheckConstraint("ck_seasons_status", "status IN ('draft', 'open', 'closed')"));
            season.HasKey(row => row.Id);
            season.Property(row => row.Name).HasMaxLength(SeasonContent.MaxName);
            season.Property(row => row.Text).HasMaxLength(SeasonContent.MaxText);
            season.Property(row => row.Status).HasMaxLength(16);
            season.Property(row => row.Version).IsConcurrencyToken();
        });

        modelBuilder.Entity<CampaignProduct>(product =>
        {
            product.ToTable("campaign_products");
            product.HasKey(row => new { row.BrandId, row.CampaignId, row.ProductId });
            product.Property(row => row.Category).HasMaxLength(64);
            product.Property(row => row.Taste).HasMaxLength(64);
        });

        modelBuilder.Entity<CampaignDecision>(decision =>
        {
            decision.ToTable("decisions");
            decision.HasKey(row => new { row.BrandId, row.Id });
            decision.Property(row => row.Decision).HasMaxLength(16);
            decision.Property(row => row.Reason).HasMaxLength(CampaignDecision.LongestReason);
            decision.HasOne<Campaign>().WithMany().HasForeignKey(row => new { row.BrandId, row.CampaignId })
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
