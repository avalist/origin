using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Origin.BuildingBlocks.Auditing;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure.Persistence;

internal sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options)
    : IdentityDbContext<Account, IdentityRole<Guid>, Guid>(options), IDataProtectionKeyContext
{
    internal const string Schema = "identity";

    public DbSet<Session> Sessions => Set<Session>();

    public DbSet<RecoveryCode> RecoveryCodes => Set<RecoveryCode>();

    public DbSet<SetupCode> SetupCodes => Set<SetupCode>();

    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema(Schema).MapAuditAppend();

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
    }
}
