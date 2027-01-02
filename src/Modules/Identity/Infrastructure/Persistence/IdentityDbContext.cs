using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure.Persistence;

internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<Account, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    internal const string Schema = "identity";

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();

    public DbSet<SetupCode> SetupCodes => Set<SetupCode>();

    public DbSet<Consumer> Consumers => Set<Consumer>();

    public DbSet<ConsumerLogin> ConsumerLogins => Set<ConsumerLogin>();

    public DbSet<ConsumerSession> ConsumerSessions => Set<ConsumerSession>();

    public DbSet<ConsumerCode> ConsumerCodes => Set<ConsumerCode>();

    public DbSet<ConsumerCodeCount> ConsumerCodeCounts => Set<ConsumerCodeCount>();

    public DbSet<ConsumerAddressKey> ConsumerAddressKeys => Set<ConsumerAddressKey>();

    public DbSet<ConsumerNotice> ConsumerNotices => Set<ConsumerNotice>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema).MapOutbox().MapHandlerReceipts();

        // Identity names its own tables, so the snake case convention leaves them alone.
        builder.Entity<Account>(account =>
        {
            account.ToTable("users");
            foreach (var name in (string[])
                     [nameof(Account.AccessFailedCount), nameof(Account.LockoutEnd), nameof(Account.LastAuthenticatorStep)])
            {
                // A save of an older copy would undo an attempt counted by another request.
                account.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Ignore);
            }
        });
        builder.Entity<IdentityRole<Guid>>(role =>
        {
            role.ToTable("roles");
            role.HasData(new IdentityRole<Guid>
            {
                Id = new Guid("0199c0de-0000-7000-8000-000000000001"),
                Name = RoleNames.Operator,
                NormalizedName = "OPERATOR",
                ConcurrencyStamp = "0199c0de-0000-7000-8000-000000000002"
            });
        });
        builder.Entity<IdentityUserRole<Guid>>().ToTable("user_roles");
        builder.Entity<IdentityUserClaim<Guid>>().ToTable("user_claims");
        builder.Entity<IdentityUserLogin<Guid>>().ToTable("user_logins");
        builder.Entity<IdentityUserToken<Guid>>().ToTable("user_tokens");
        builder.Entity<IdentityRoleClaim<Guid>>().ToTable("role_claims");

        builder.Entity<Session>(session =>
        {
            session.ToTable("sessions");
            session.Property(row => row.Stage).HasConversion<string>().HasMaxLength(16);
            // Sessions from before there were two areas are operators' sessions, so the column starts as admin.
            session.Property(row => row.Audience)
                .HasConversion(audience => audience == SessionAudience.Brand ? "brand" : "admin",
                    stored => stored == "brand" ? SessionAudience.Brand : SessionAudience.Admin)
                .HasMaxLength(8)
                .HasDefaultValue(SessionAudience.Admin);
            session.HasIndex(row => row.TokenHash).IsUnique();
            session.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId);
        });
        builder.Entity<RecoveryCode>(code =>
        {
            code.ToTable("recovery_codes");
            code.HasIndex(row => new { row.AccountId, row.CodeHash }).IsUnique();
            code.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId);
        });
        builder.Entity<SetupCode>(code =>
        {
            code.ToTable("setup_codes");
            // One live code per account, even if two resets run at once.
            code.HasIndex(row => row.AccountId).IsUnique();
            code.HasOne<Account>().WithMany().HasForeignKey(row => row.AccountId);
        });
        builder.Entity<DataProtectionKey>().ToTable("data_protection_keys");

        // Consumers are not users: they share no table with operators and brand accounts.
        builder.Entity<Consumer>(consumer =>
        {
            consumer.ToTable("consumers");
            consumer.Property(row => row.Id).ValueGeneratedNever();
            consumer.Property(row => row.Email).HasMaxLength(Consumer.EmailLength);
            // Decides which of two codes opens the account if both are entered at once.
            consumer.HasIndex(row => row.Email).IsUnique();
        });
        builder.Entity<ConsumerLogin>(login =>
        {
            login.ToTable("consumer_logins");
            login.HasKey(row => new { row.Provider, row.Subject });
            login.Property(row => row.Provider).HasMaxLength(ProviderAccount.ProviderLength);
            login.Property(row => row.Subject).HasMaxLength(ProviderAccount.SubjectLength);
            login.HasIndex(row => new { row.ConsumerId, row.Provider }).IsUnique();
            login.HasOne<Consumer>().WithMany().HasForeignKey(row => row.ConsumerId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<ConsumerSession>(session =>
        {
            session.ToTable("consumer_sessions");
            session.Property(row => row.Id).ValueGeneratedNever();
            session.HasIndex(row => row.TokenHash).IsUnique();
            session.HasOne<Consumer>().WithMany().HasForeignKey(row => row.ConsumerId).OnDelete(DeleteBehavior.Cascade);
        });
        builder.Entity<ConsumerCode>(code =>
        {
            code.ToTable("consumer_codes");
            code.Property(row => row.Id).ValueGeneratedNever();
            code.Property(row => row.Purpose).HasMaxLength(16);
            code.Property(row => row.Email).HasMaxLength(Consumer.EmailLength);
            code.HasIndex(row => row.BrowserHash).IsUnique();
            code.HasIndex(row => new { row.Email, row.CreatedAt });
            code.HasOne<Consumer>().WithMany().HasForeignKey(row => row.ConsumerId).OnDelete(DeleteBehavior.Cascade);
        });
        // No reference to the account or the code, because the limit must outlive a deletion.
        builder.Entity<ConsumerCodeCount>(count =>
        {
            count.ToTable("consumer_code_counts");
            count.Property(row => row.Id).ValueGeneratedNever();
            count.HasIndex(row => new { row.AddressHash, row.CreatedAt });
        });
        builder.Entity<ConsumerAddressKey>(key =>
        {
            key.ToTable("consumer_address_keys");
            key.Property(row => row.Id).ValueGeneratedNever();
        });
        // No reference to the account, because it must outlive a deletion.
        builder.Entity<ConsumerNotice>(notice =>
        {
            notice.ToTable("consumer_notices");
            notice.Property(row => row.Id).ValueGeneratedNever();
            notice.Property(row => row.Kind).HasMaxLength(32);
            notice.Property(row => row.Address).HasMaxLength(Consumer.EmailLength);
        });
    }
}
