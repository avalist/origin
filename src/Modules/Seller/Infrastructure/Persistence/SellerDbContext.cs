using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Infrastructure.Persistence;

/// <summary>
/// Every brand-owned table has <c>brand_id</c>, and references between them include it, so that the database refuses
/// a row that joins two brands.
/// </summary>
internal sealed class SellerDbContext(DbContextOptions<SellerDbContext> options) : DbContext(options)
{
    internal const string Schema = "seller";

    /// <summary>Decides which of two brands gets a slug that both choose at once.</summary>
    internal const string UniqueSlug = "ix_brands_slug";

    public DbSet<Brand> Brands => Set<Brand>();

    public DbSet<Invitation> Invitations => Set<Invitation>();

    public DbSet<InvitationSend> InvitationSends => Set<InvitationSend>();

    public DbSet<Membership> Memberships => Set<Membership>();

    public DbSet<MembershipRight> MembershipRights => Set<MembershipRight>();

    public DbSet<AgreementAcceptance> AgreementAcceptances => Set<AgreementAcceptance>();

    public DbSet<Submission> Submissions => Set<Submission>();

    public DbSet<SubmissionDocument> SubmissionDocuments => Set<SubmissionDocument>();

    public DbSet<EvidenceFile> EvidenceFiles => Set<EvidenceFile>();

    public DbSet<Approval> Approvals => Set<Approval>();

    public DbSet<Channel> Channels => Set<Channel>();

    public DbSet<ChannelOpenReview> ChannelOpenReviews => Set<ChannelOpenReview>();

    public DbSet<EnforcementAction> EnforcementActions => Set<EnforcementAction>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();
        var roles = InList("role", [BrandRoles.Owner, BrandRoles.Staff]);
        var rights = Array(BrandRights.All);

        modelBuilder.Entity<Brand>(brand =>
        {
            brand.ToTable("brands", table =>
            {
                table.HasCheckConstraint("ck_brands_name", "char_length(name) > 0");
                table.HasCheckConstraint("ck_brands_categories",
                    $"cardinality(categories) > 0 AND categories <@ {Array(BrandCategories.All)}");
                table.HasCheckConstraint("ck_brands_slug",
                    $"char_length(slug) BETWEEN {ShopSlug.ShortestLength} AND {ShopSlug.LongestLength} "
                    + "AND slug ~ '^[a-z0-9]+(-[a-z0-9]+)*$' AND slug ~ '[a-z]'");
            });
            brand.Property(row => row.Id).ValueGeneratedNever();
            brand.Property(row => row.Name).HasMaxLength(BrandLimits.Name);
            brand.Property(row => row.Version).IsConcurrencyToken();
            brand.HasIndex(row => new { row.CreatedAt, row.Id });
            brand.HasIndex(row => row.Slug).IsUnique().HasDatabaseName(UniqueSlug);
        });

        modelBuilder.Entity<Invitation>(invitation =>
        {
            invitation.ToTable("invitations", table =>
            {
                table.HasCheckConstraint("ck_invitations_role", roles);
                table.HasCheckConstraint("ck_invitations_status", InList("status",
                    [InvitationStatus.Pending, InvitationStatus.Accepted, InvitationStatus.Revoked]));
                table.HasCheckConstraint("ck_invitations_rights", $"rights <@ {rights}");
            });
            invitation.Property(row => row.Id).ValueGeneratedNever();
            invitation.HasAlternateKey(row => new { row.BrandId, row.Id });
            invitation.Property(row => row.Role).HasMaxLength(8);
            invitation.Property(row => row.Status).HasMaxLength(16);
            invitation.Property(row => row.Email).HasMaxLength(Invitation.EmailLength);
            invitation.Property(row => row.NormalizedEmail).HasMaxLength(Invitation.EmailLength);
            invitation.Property(row => row.Reason).HasMaxLength(Invitation.ReasonLength);
            invitation.HasIndex(row => row.TokenHash).IsUnique();
            invitation.HasIndex(row => row.BrandId, "ix_invitations_pending_owner").IsUnique()
                .HasFilter("status = 'pending' AND role = 'owner'")
                .HasDatabaseName("ix_invitations_pending_owner");
            invitation.HasIndex(row => new { row.BrandId, row.NormalizedEmail }, "ix_invitations_pending_email")
                .IsUnique().HasFilter("status = 'pending'")
                .HasDatabaseName("ix_invitations_pending_email");
            invitation.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<InvitationSend>(send =>
        {
            send.ToTable("invitation_sends");
            send.Property(row => row.Id).ValueGeneratedNever();
            send.HasAlternateKey(row => new { row.BrandId, row.Id });
            send.HasIndex(row => new { row.BrandId, row.InvitationId, row.IssueNumber }).IsUnique();
            send.HasIndex(row => new { row.BrandId, row.SentAt });
            send.HasOne<Invitation>().WithMany().HasForeignKey(row => new { row.BrandId, row.InvitationId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Membership>(membership =>
        {
            membership.ToTable("memberships", table => table.HasCheckConstraint("ck_memberships_role", roles));
            membership.Property(row => row.Id).ValueGeneratedNever();
            membership.HasAlternateKey(row => new { row.BrandId, row.Id });
            membership.Property(row => row.Role).HasMaxLength(8);
            membership.Property(row => row.Version).IsConcurrencyToken();
            membership.HasIndex(row => row.AccountId, "ix_memberships_active_account").IsUnique()
                .HasFilter("ended_at IS NULL")
                .HasDatabaseName("ix_memberships_active_account");
            membership.HasIndex(row => row.BrandId, "ix_memberships_active_owner").IsUnique()
                .HasFilter("ended_at IS NULL AND role = 'owner'")
                .HasDatabaseName("ix_memberships_active_owner");
            membership.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<MembershipRight>(right =>
        {
            right.ToTable("membership_rights", table => table.HasCheckConstraint(
                "ck_membership_rights_right", InList("\"right\"", BrandRights.All)));
            right.HasKey(row => new { row.BrandId, row.MembershipId, row.Right });
            right.Property(row => row.Right).HasMaxLength(32);
            right.HasOne<Membership>().WithMany().HasForeignKey(row => new { row.BrandId, row.MembershipId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.MapVerification();

        modelBuilder.Entity<EnforcementAction>(action =>
        {
            action.ToTable("enforcement_actions", table =>
            {
                table.HasCheckConstraint("ck_enforcement_actions_kind", InList("kind", EnforcementKind.All));
                table.HasCheckConstraint("ck_enforcement_actions_target", InList("target", EnforcementTarget.All));
                table.HasCheckConstraint("ck_enforcement_actions_termination", "kind <> 'termination' OR target = 'brand'");
                table.HasCheckConstraint("ck_enforcement_actions_product",
                    "num_nonnulls(product_id, product_title) = CASE target WHEN 'product' THEN 2 ELSE 0 END");
                table.HasCheckConstraint("ck_enforcement_actions_update",
                    "num_nonnulls(update_id, update_text) = CASE target WHEN 'update' THEN 2 ELSE 0 END");
                table.HasCheckConstraint("ck_enforcement_actions_lifted",
                    "num_nonnulls(lifted_by, lifted_at, lift_reason) IN (0, 3) AND (kind <> 'warning' OR lifted_at IS NULL)");
            });
            action.Property(row => row.Id).ValueGeneratedNever();
            action.Property(row => row.Kind).HasMaxLength(16);
            action.Property(row => row.Target).HasMaxLength(16);
            action.Property(row => row.ProductTitle).HasMaxLength(EnforcementAction.ProductTitleLength);
            action.Property(row => row.UpdateText).HasMaxLength(EnforcementAction.UpdateTextLength);
            action.Property(row => row.Reason).HasMaxLength(VerificationLimits.Reason);
            action.Property(row => row.Note).HasMaxLength(EnforcementAction.NoteLength);
            action.Property(row => row.LiftReason).HasMaxLength(VerificationLimits.Reason);
            // Also serves the question that every surface asks: what is hidden now.
            action.HasIndex(row => new { row.BrandId, row.Kind, row.Target, row.ProductId, row.UpdateId },
                    "ix_enforcement_actions_active")
                .IsUnique().AreNullsDistinct(false)
                .HasFilter("lifted_at IS NULL AND kind <> 'warning'")
                .HasDatabaseName("ix_enforcement_actions_active");
            action.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });
    }

    internal static string InList(string column, IEnumerable<string> values) => $"{column} IN ({Quoted(values)})";

    internal static string Array(IEnumerable<string> values) => $"ARRAY[{Quoted(values)}]::text[]";

    private static string Quoted(IEnumerable<string> values) => string.Join(", ", values.Select(value => $"'{value}'"));
}
