using System.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Persistence;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.ReferenceModule.Domain;

namespace Origin.WebApi.IntegrationTests.Audit;

public sealed class AuditAppendTests(DatabaseFixture database) : DatabaseTest(database)
{
    private const string Counts =
        "SELECT (SELECT count(*) FROM reference.items) || ' ' || (SELECT count(*) FROM audit.records)";

    [Fact]
    public async Task RecordWithoutARequestStillHasATraceId()
    {
        Activity.Current = null;

        await SaveAsync(new Item("first", 1), Entry());

        var traceId = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, "SELECT trace_id FROM audit.records"));
        Assert.Matches("^[0-9a-f]{32}$", traceId);
    }

    [Fact]
    public async Task ApiRoleCannotAlterRecords()
    {
        await SaveAsync(new Item("first", 1), Entry());

        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(Database.App, "UPDATE audit.records SET reason = 'changed'"));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
        Assert.Equal(["1 1"], await DatabaseFixture.QueryAsync(Database.App, Counts));
    }

    private static AuditEntry Entry() => new(
        AuditActions.OperatorRevoked, new AuditActor("operator", "a1"), new AuditTarget("operator", "b2"), AuditOutcome.Success);

    // Uses the API role, so this also proves that the API can append.
    private async Task SaveAsync(Item item, AuditEntry entry)
    {
        await using var context = new AuditedContext(
            ModuleDatabase.CreateOptions<AuditedContext>(Database.App, "reference"));
        context.Add(item);
        context.AppendAudit(entry, TimeProvider.System);
        await context.SaveChangesAsync(CancellationToken);
    }

    /// <summary>What a module's context looks like when it also appends audit records.</summary>
    private sealed class AuditedContext(DbContextOptions<AuditedContext> options) : DbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.HasDefaultSchema("reference").MapAuditAppend();
            modelBuilder.Entity<Item>(item =>
            {
                item.ToTable("items");
                item.Property<uint>("Version").IsRowVersion();
            });
        }
    }
}