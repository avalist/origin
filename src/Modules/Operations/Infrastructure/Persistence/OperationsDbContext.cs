using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;

namespace Origin.Modules.Operations.Infrastructure.Persistence;

internal sealed class OperationsDbContext(DbContextOptions<OperationsDbContext> options) : DbContext(options)
{
    internal const string Schema = "operations";
    internal const string StateIndex = "ix_stage_states_activity_brand_id";

    public DbSet<StageState> StageStates => Set<StageState>();

    public DbSet<StageHistory> StageHistory => Set<StageHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapAuditAppend().MapOutbox();

        modelBuilder.Entity<StageState>(state =>
        {
            state.ToTable("stage_states");
            state.Property(row => row.Id).ValueGeneratedNever();
            state.Property(row => row.Activity).HasMaxLength(32);
            state.Property(row => row.Version).IsConcurrencyToken();
            // A missing brand counts as a value, so the whole activity also has one row.
            state.HasIndex(row => new { row.Activity, row.BrandId }).IsUnique().AreNullsDistinct(false)
                .HasDatabaseName(StateIndex);
            state.ComplexProperty(row => row.Approval, approval =>
            {
                approval.Property(value => value.Environment).HasMaxLength(RecoverySettings.MaxLength);
                approval.Property(value => value.RecoveryPeriod).HasMaxLength(RecoverySettings.MaxLength);
                approval.Property(value => value.PolicyVersion).HasMaxLength(StageLimits.PolicyVersion);
                approval.Property(value => value.FounderName).HasMaxLength(StageLimits.FounderName);
                approval.Property(value => value.EvidenceReference).HasMaxLength(StageLimits.EvidenceReference);
            });
            state.ComplexProperty(row => row.Pause, pause =>
            {
                pause.Property(value => value.Reason).HasMaxLength(StageLimits.Reason);
                pause.Property(value => value.AlternateChannel).HasMaxLength(StageLimits.AlternateChannel);
            });
        });

        modelBuilder.Entity<StageHistory>(history =>
        {
            history.ToTable("stage_history");
            history.Property(row => row.Id).ValueGeneratedNever();
            history.Property(row => row.Activity).HasMaxLength(32);
            history.Property(row => row.Change).HasMaxLength(16);
            history.Property(row => row.Reason).HasMaxLength(StageLimits.Reason);
            history.Property(row => row.AlternateChannel).HasMaxLength(StageLimits.AlternateChannel);
            history.Property(row => row.Environment).HasMaxLength(RecoverySettings.MaxLength);
            history.Property(row => row.RecoveryPeriod).HasMaxLength(RecoverySettings.MaxLength);
            history.Property(row => row.PolicyVersion).HasMaxLength(StageLimits.PolicyVersion);
            history.Property(row => row.FounderName).HasMaxLength(StageLimits.FounderName);
            history.Property(row => row.EvidenceReference).HasMaxLength(StageLimits.EvidenceReference);
            history.HasIndex(row => new { row.Activity, row.OccurredAt, row.Id });
        });
    }
}
