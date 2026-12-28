using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;

namespace Origin.BackgroundJobs.TestWorker;

/// <summary>A database effect. Nothing stops duplicates here, so tests can count them.</summary>
internal sealed class Effect
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid EventId { get; init; }
    public required string Handler { get; init; }
    public int ProcessId { get; init; } = Environment.ProcessId;
}

/// <summary>Stands for a call to another system: it is saved at once and outside the handler's changes.</summary>
internal sealed class ExternalCall
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
    public required Guid EventId { get; init; }
}

internal sealed class Latest
{
    public required Guid Id { get; init; }
    public int Version { get; set; }
}

internal sealed class JobsDbContext(DbContextOptions<JobsDbContext> options) : DbContext(options)
{
    internal const string Schema = "jobs";

    public DbSet<Effect> Effects => Set<Effect>();

    public DbSet<ExternalCall> ExternalCalls => Set<ExternalCall>();

    public DbSet<Latest> Latest => Set<Latest>();

    public static JobsDbContext Create(string connectionString) =>
        new(ModuleDatabase.CreateOptions<JobsDbContext>(connectionString, Schema));

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema).MapAuditAppend().MapOutbox().MapHandlerReceipts();
        modelBuilder.Entity<Effect>(effect =>
        {
            effect.ToTable("effects", table => table.HasCheckConstraint("ck_effects_handler", "handler <> 'invalid'"));
            effect.Property(row => row.Id).ValueGeneratedNever();
        });
        modelBuilder.Entity<ExternalCall>(call =>
        {
            call.ToTable("external_calls");
            call.Property(row => row.Id).ValueGeneratedNever();
        });
        modelBuilder.Entity<Latest>(latest =>
        {
            latest.ToTable("latest");
            latest.Property(row => row.Id).ValueGeneratedNever();
            latest.Property(row => row.Version).IsConcurrencyToken();
        });
    }
}

internal sealed class JobsDbContextFactory : IDesignTimeDbContextFactory<JobsDbContext>
{
    public JobsDbContext CreateDbContext(string[] args) => JobsDbContext.Create("Host=localhost;Database=businessdb");
}
