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
    public async Task ChangeAndRecordCommitTogether()
    {
        await SaveAsync(new Item("first", 1), Entry());

        Assert.Equal(["1 1"], await DatabaseFixture.QueryAsync(Database.App, Counts));
    }

    [Theory]
    [InlineData(-1, 1)] // The change breaks a check constraint.
    [InlineData(1, 301)] // The record is over the reason's length limit.
    public async Task NeitherIsSavedWhenOneFails(int quantity, int reasonLength)
    {
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            SaveAsync(new Item("first", quantity), Entry() with { Reason = new string('r', reasonLength) }));

        Assert.Equal(["0 0"], await DatabaseFixture.QueryAsync(Database.App, Counts));
    }

    [Fact]
    public async Task RecordHoldsEveryFieldAndTheCurrentTraceId()
    {
        using var activity = new Activity("test").SetIdFormat(ActivityIdFormat.W3C).Start();
        var time = new FixedTime(new DateTimeOffset(2026, 12, 27, 8, 30, 0, TimeSpan.Zero));

        await SaveAsync(new Item("first", 1), Entry() with
        {
            Scope = new AuditTarget("roaster", "r1"),
            Reason = "Left the company",
            Changes = new AuditChanges("status").Add("status", "active", "revoked")
        }, time);

        Assert.Equal(
            [$"operator|a1|operator.revoked|operator|b2|roaster|r1|success|Left the company|active|revoked|2026-12-27 08:30:00|{activity.TraceId}"],
            await DatabaseFixture.QueryAsync(Database.App, """
                SELECT concat_ws('|', actor_type, actor_id, action, target_type, target_id, scope_type, scope_id, outcome,
                    reason, changes #>> '{status,from}', changes #>> '{status,to}',
                    to_char(occurred_at AT TIME ZONE 'UTC', 'YYYY-MM-DD HH24:MI:SS'), trace_id)
                FROM audit.records
                """));
    }

    [Fact]
    public async Task RecordWithoutARequestStillHasATraceId()
    {
        Activity.Current = null;

        await SaveAsync(new Item("first", 1), Entry());

        var traceId = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, "SELECT trace_id FROM audit.records"));
        Assert.Matches("^[0-9a-f]{32}$", traceId);
    }

    [Theory]
    [InlineData("UPDATE audit.records SET reason = 'changed'")]
    [InlineData("DELETE FROM audit.records")]
    [InlineData("TRUNCATE audit.records")]
    public async Task ApiRoleCannotAlterRecords(string sql)
    {
        await SaveAsync(new Item("first", 1), Entry());

        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(Database.App, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
        Assert.Equal(["1 1"], await DatabaseFixture.QueryAsync(Database.App, Counts));
    }

    private static AuditEntry Entry() => new(
        AuditActions.OperatorRevoked, new AuditActor("operator", "a1"), new AuditTarget("operator", "b2"), AuditOutcome.Success);

    // Uses the API role, so this also proves that the API can append.
    private async Task SaveAsync(Item item, AuditEntry entry, TimeProvider? time = null)
    {
        await using var context = new AuditedContext(
            ModuleDatabase.CreateOptions<AuditedContext>(Database.App, "reference"));
        context.Add(item);
        context.AppendAudit(entry, time ?? TimeProvider.System);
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

    private sealed class FixedTime(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}