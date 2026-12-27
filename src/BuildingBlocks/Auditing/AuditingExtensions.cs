using Microsoft.EntityFrameworkCore;

namespace Origin.BuildingBlocks.Auditing;

/// <summary>
/// The approved exception to "a module uses only its own schema": any module can append to the audit table in the
/// same <c>SaveChanges</c> as its own change.
/// </summary>
public static class AuditingExtensions
{
    public const string Schema = "audit";

    public const string Table = "records";

    /// <summary>Maps the audit table for appending. Only the Audit module's migrations create it.</summary>
    public static ModelBuilder MapAuditAppend(this ModelBuilder modelBuilder)
    {
        ArgumentNullException.ThrowIfNull(modelBuilder);
        return modelBuilder.MapAuditRecords(excludeFromMigrations: true);
    }

    /// <summary>Adds one record to the context. It is saved, or not, together with the caller's other changes.</summary>
    public static void AppendAudit(this DbContext context, AuditEntry entry, TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(entry);
        ArgumentNullException.ThrowIfNull(time);
        context.Add(AuditRecord.From(entry, time.GetUtcNow()));
    }

    internal static ModelBuilder MapAuditRecords(this ModelBuilder modelBuilder, bool excludeFromMigrations)
    {
        modelBuilder.Entity<AuditRecord>(record =>
        {
            record.ToTable(Table, Schema, table => table.ExcludeFromMigrations(excludeFromMigrations));
            record.HasKey(row => row.Id);
            record.Property(row => row.Id).HasColumnName("id").ValueGeneratedNever();
            record.Property(row => row.OccurredAt).HasColumnName("occurred_at");
            record.Property(row => row.ActorType).HasColumnName("actor_type").HasMaxLength(32);
            record.Property(row => row.ActorId).HasColumnName("actor_id").HasMaxLength(128);
            record.Property(row => row.Action).HasColumnName("action").HasMaxLength(64);
            record.Property(row => row.TargetType).HasColumnName("target_type").HasMaxLength(64);
            record.Property(row => row.TargetId).HasColumnName("target_id").HasMaxLength(128);
            record.Property(row => row.ScopeType).HasColumnName("scope_type").HasMaxLength(64);
            record.Property(row => row.ScopeId).HasColumnName("scope_id").HasMaxLength(128);
            record.Property(row => row.Outcome).HasColumnName("outcome").HasMaxLength(16);
            record.Property(row => row.Reason).HasColumnName("reason").HasMaxLength(300);
            record.Property(row => row.Changes).HasColumnName("changes").HasColumnType("jsonb");
            record.Property(row => row.TraceId).HasColumnName("trace_id").HasMaxLength(32);
            record.HasIndex(row => new { row.OccurredAt, row.Id });
            record.HasIndex(row => new { row.ActorType, row.ActorId, row.OccurredAt });
            record.HasIndex(row => new { row.TargetType, row.TargetId, row.OccurredAt });
        });
        return modelBuilder;
    }
}