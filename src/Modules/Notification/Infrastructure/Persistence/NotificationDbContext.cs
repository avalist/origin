using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Notification.Domain;

namespace Origin.Modules.Notification.Infrastructure.Persistence;

internal sealed class NotificationDbContext(DbContextOptions<NotificationDbContext> options) : DbContext(options)
{
    internal const string Schema = "notification";

    public DbSet<Notice> Notices => Set<Notice>();

    public DbSet<NoticeEmail> Emails => Set<NoticeEmail>();

    public DbSet<EmailAttempt> EmailAttempts => Set<EmailAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        modelBuilder.Entity<Notice>(notice =>
        {
            notice.ToTable("notices");
            notice.Property(row => row.Id).ValueGeneratedNever();
            notice.Property(row => row.TemplateKey).HasMaxLength(64);
            notice.Property(row => row.Activity).HasMaxLength(32);
            notice.HasIndex(row => new { row.EventId, row.AccountId }).IsUnique();
            notice.HasIndex(row => new { row.AccountId, row.OccurredAt, row.Id });
        });

        modelBuilder.Entity<NoticeEmail>(email =>
        {
            email.ToTable("emails", table => table.HasCheckConstraint("ck_emails_one_kind",
                "num_nonnulls(notice_id, invitation_id, owner_brand_id, consumer_mail_id) = 1"
                + " AND (invitation_id IS NULL) = (issue_number IS NULL)"
                + " AND (owner_brand_id IS NULL) = (owner_template IS NULL)"
                + " AND (owner_brand_id IS NULL) = (source_event_id IS NULL)"));
            email.Property(row => row.Id).ValueGeneratedNever();
            email.HasIndex(row => row.NoticeId).IsUnique();
            email.HasIndex(row => new { row.InvitationId, row.IssueNumber }).IsUnique();
            email.Property(row => row.OwnerTemplate).HasMaxLength(64);
            email.HasIndex(row => row.SourceEventId).IsUnique();
            email.HasIndex(row => row.ConsumerMailId).IsUnique();
            email.HasOne<Notice>().WithOne().HasForeignKey<NoticeEmail>(row => row.NoticeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<EmailAttempt>(attempt =>
        {
            attempt.ToTable("email_attempts");
            attempt.Property(row => row.Id).ValueGeneratedNever();
            attempt.Property(row => row.Result).HasMaxLength(32);
            attempt.Property(row => row.Code).HasMaxLength(64);
            attempt.HasOne<NoticeEmail>().WithMany().HasForeignKey(row => row.EmailId);
        });
    }
}
