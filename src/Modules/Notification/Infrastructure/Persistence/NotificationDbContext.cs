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
            email.ToTable("emails");
            email.Property(row => row.Id).ValueGeneratedNever();
            email.HasIndex(row => row.NoticeId).IsUnique();
            email.HasOne<Notice>().WithOne().HasForeignKey<NoticeEmail>(row => row.NoticeId);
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
