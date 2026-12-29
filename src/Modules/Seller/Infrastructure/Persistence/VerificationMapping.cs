using Microsoft.EntityFrameworkCore;
using Origin.Modules.Seller.Domain;
using static Origin.Modules.Seller.Infrastructure.Persistence.SellerDbContext;

namespace Origin.Modules.Seller.Infrastructure.Persistence;

/// <summary>The agreement, submissions, evidence, approvals and channels.</summary>
internal static class VerificationMapping
{
    public static void MapVerification(this ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AgreementAcceptance>(acceptance =>
        {
            acceptance.ToTable("agreement_acceptances");
            acceptance.Property(row => row.Id).ValueGeneratedNever();
            acceptance.HasAlternateKey(row => new { row.BrandId, row.Id });
            acceptance.Property(row => row.Fingerprint).HasMaxLength(AgreementVersion.FingerprintLength);
            acceptance.HasIndex(row => new { row.BrandId, row.AgreementVersion, row.AccountId }).IsUnique();
            acceptance.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Submission>(submission =>
        {
            submission.ToTable("submissions", table =>
            {
                table.HasCheckConstraint("ck_submissions_status", InList("status", SubmissionStatus.All));
                table.HasCheckConstraint("ck_submissions_seller_type", InList("seller_type", SellerTypes.All));
                table.HasCheckConstraint("ck_submissions_categories", $"categories <@ {Array(BrandCategories.All)}");
                table.HasCheckConstraint("ck_submissions_roles", $"roles <@ {Array(SellerRoles.All)}");
                table.HasCheckConstraint("ck_submissions_submitted",
                    "num_nonnulls(submitted_at, submitted_by, acceptance_id) = CASE status WHEN 'draft' THEN 0 ELSE 3 END");
                table.HasCheckConstraint("ck_submissions_decided",
                    "num_nonnulls(decided_at, decided_by) = CASE WHEN status IN ('draft', 'submitted') THEN 0 ELSE 2 END");
                table.HasCheckConstraint("ck_submissions_reason",
                    "status NOT IN ('correction_required', 'rejected') OR decision_reason IS NOT NULL");
            });
            submission.Property(row => row.Id).ValueGeneratedNever();
            submission.HasAlternateKey(row => new { row.BrandId, row.Id });
            submission.Property(row => row.Status).HasMaxLength(20);
            submission.Property(row => row.SellerType).HasMaxLength(8);
            submission.Property(row => row.LegalName).HasMaxLength(VerificationLimits.Name);
            submission.Property(row => row.RegistrationNumber).HasMaxLength(VerificationLimits.RegistrationNumber);
            submission.Property(row => row.AddressLine).HasMaxLength(VerificationLimits.AddressLine);
            submission.Property(row => row.Subdistrict).HasMaxLength(VerificationLimits.Area);
            submission.Property(row => row.District).HasMaxLength(VerificationLimits.Area);
            submission.Property(row => row.Province).HasMaxLength(VerificationLimits.Area);
            submission.Property(row => row.PostalCode).HasMaxLength(VerificationLimits.PostalCode);
            submission.Property(row => row.ContactName).HasMaxLength(VerificationLimits.Name);
            submission.Property(row => row.ContactEmail).HasMaxLength(VerificationLimits.Email);
            submission.Property(row => row.ContactPhone).HasMaxLength(VerificationLimits.Phone);
            submission.Property(row => row.PublicName).HasMaxLength(VerificationLimits.Name);
            submission.Property(row => row.PublicEmail).HasMaxLength(VerificationLimits.Email);
            submission.Property(row => row.PublicPhone).HasMaxLength(VerificationLimits.Phone);
            submission.Property(row => row.NoFoodPermitReason).HasMaxLength(VerificationLimits.Reason);
            submission.Property(row => row.DecisionReason).HasMaxLength(VerificationLimits.Reason);
            submission.Property(row => row.Version).IsConcurrencyToken();
            submission.HasIndex(row => new { row.BrandId, row.Number }).IsUnique();
            submission.HasIndex(row => row.BrandId, "ix_submissions_in_progress").IsUnique()
                .HasFilter("status IN ('draft', 'submitted')")
                .HasDatabaseName("ix_submissions_in_progress");
            submission.HasIndex(row => new { row.SubmittedAt, row.Id }, "ix_submissions_waiting")
                .HasFilter("status = 'submitted'")
                .HasDatabaseName("ix_submissions_waiting");
            submission.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
            submission.HasOne<AgreementAcceptance>().WithMany().HasForeignKey(row => new { row.BrandId, row.AcceptanceId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<EvidenceFile>(file =>
        {
            file.ToTable("evidence_files", table =>
            {
                table.HasCheckConstraint("ck_evidence_files_state", InList("state", EvidenceFileState.All));
                table.HasCheckConstraint("ck_evidence_files_times",
                    "(state = 'removed') = (removed_at IS NOT NULL) AND (state = 'removed' OR (state = 'stored') = (stored_at IS NOT NULL))");
            });
            file.Property(row => row.Id).ValueGeneratedNever();
            file.HasAlternateKey(row => new { row.BrandId, row.Id });
            file.Property(row => row.ObjectKey).HasMaxLength(EvidenceFile.KeyLength);
            file.Property(row => row.ContentType).HasMaxLength(32);
            file.Property(row => row.State).HasMaxLength(16);
            file.HasIndex(row => row.ObjectKey).IsUnique();
            file.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<SubmissionDocument>(document =>
        {
            document.ToTable("submission_documents", table =>
            {
                table.HasCheckConstraint("ck_submission_documents_type", InList("type", DocumentTypes.All));
                table.HasCheckConstraint("ck_submission_documents_expiry", "NOT never_expires OR expires_on IS NULL");
            });
            document.HasKey(row => new { row.BrandId, row.SubmissionId, row.FileId });
            document.Property(row => row.Type).HasMaxLength(16);
            document.HasOne<Submission>().WithMany().HasForeignKey(row => new { row.BrandId, row.SubmissionId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
            document.HasOne<EvidenceFile>().WithMany().HasForeignKey(row => new { row.BrandId, row.FileId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Approval>(approval =>
        {
            approval.ToTable("approvals", table =>
            {
                table.HasCheckConstraint("ck_approvals_valid_until", "valid_until > started_at");
                table.HasCheckConstraint("ck_approvals_ended", "(ended_at IS NULL) = (ended_by IS NULL)");
            });
            approval.Property(row => row.Id).ValueGeneratedNever();
            approval.HasAlternateKey(row => new { row.BrandId, row.Id });
            approval.Property(row => row.EndReason).HasMaxLength(VerificationLimits.Reason);
            approval.HasIndex(row => row.BrandId, "ix_approvals_current").IsUnique()
                .HasFilter("ended_at IS NULL")
                .HasDatabaseName("ix_approvals_current");
            approval.HasIndex(row => new { row.BrandId, row.SubmissionId }).IsUnique();
            approval.HasOne<Submission>().WithMany().HasForeignKey(row => new { row.BrandId, row.SubmissionId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Channel>(channel =>
        {
            channel.ToTable("channels", table =>
                table.HasCheckConstraint("ck_channels_type", InList("type", ChannelTypes.All)));
            channel.Property(row => row.Id).ValueGeneratedNever();
            channel.HasAlternateKey(row => new { row.BrandId, row.Id });
            channel.Property(row => row.Type).HasMaxLength(16);
            channel.Property(row => row.Address).HasMaxLength(Channel.AddressLength);
            // Finds the same address at another brand.
            channel.HasIndex(row => row.Address);
            channel.HasOne<Brand>().WithMany().HasForeignKey(row => row.BrandId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ChannelCheck>(check =>
        {
            check.ToTable("channel_checks", table =>
            {
                table.HasCheckConstraint("ck_channel_checks_status", InList("status", ChannelCheckStatus.All));
                table.HasCheckConstraint("ck_channel_checks_submitted",
                    "status = 'cancelled' OR (status = 'open') = (submitted_at IS NULL)");
                table.HasCheckConstraint("ck_channel_checks_decided",
                    "num_nonnulls(decided_at, decided_by) = CASE WHEN status IN ('verified', 'refused') THEN 2 ELSE 0 END");
                table.HasCheckConstraint("ck_channel_checks_verified",
                    "num_nonnulls(found_at, valid_until) = CASE status WHEN 'verified' THEN 2 ELSE 0 END");
                table.HasCheckConstraint("ck_channel_checks_refused",
                    "(status = 'refused') = (refusal_reason IS NOT NULL)");
                table.HasCheckConstraint("ck_channel_checks_withdrawn",
                    "num_nonnulls(withdrawn_at, withdrawn_by, withdrawal_reason) IN (0, CASE status WHEN 'verified' THEN 3 ELSE 0 END)");
            });
            check.Property(row => row.Id).ValueGeneratedNever();
            check.HasAlternateKey(row => new { row.BrandId, row.Id });
            check.Property(row => row.Code).HasMaxLength(ChannelCheck.CodeLength);
            check.Property(row => row.Status).HasMaxLength(16);
            check.Property(row => row.FoundAt).HasMaxLength(VerificationLimits.Reason);
            check.Property(row => row.RefusalReason).HasMaxLength(VerificationLimits.Reason);
            check.Property(row => row.WithdrawalReason).HasMaxLength(VerificationLimits.Reason);
            check.HasIndex(row => new { row.BrandId, row.ChannelId }, "ix_channel_checks_in_progress").IsUnique()
                .HasFilter("status IN ('open', 'waiting')")
                .HasDatabaseName("ix_channel_checks_in_progress");
            check.HasIndex(row => new { row.SubmittedAt, row.Id }, "ix_channel_checks_waiting")
                .HasFilter("status = 'waiting'")
                .HasDatabaseName("ix_channel_checks_waiting");
            check.HasOne<Channel>().WithMany().HasForeignKey(row => new { row.BrandId, row.ChannelId })
                .HasPrincipalKey(row => new { row.BrandId, row.Id }).OnDelete(DeleteBehavior.Restrict);
        });
    }
}
