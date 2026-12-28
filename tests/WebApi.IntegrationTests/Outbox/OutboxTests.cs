using Microsoft.EntityFrameworkCore;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Outbox;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>TF-10: events are saved with their change and handled once, whatever goes wrong.</summary>
public sealed class OutboxTests(DatabaseFixture database) : OutboxTest(database)
{
    [Theory]
    [InlineData("nothing", "1 1 1")]
    [InlineData("change", "0 0 0")]
    [InlineData("audit", "0 0 0")]
    [InlineData("event", "0 0 0")]
    public async Task AChangeItsAuditRecordAndItsEventAreSavedTogether(string failing, string saved)
    {
        if (failing == "event")
            await DatabaseFixture.ExecuteAsync(Database.Migrator, "ALTER TABLE jobs.outbox_messages ADD CHECK (attempts > 0)");

        await using var context = JobsDbContext.Create(Database.App);
        context.Add(new Effect { EventId = Guid.CreateVersion7(), Handler = failing == "change" ? "invalid" : "valid" });
        context.AppendAudit(
            new AuditEntry(AuditActions.StagePaused, new AuditActor("operator", "a1"), new AuditTarget("activity"), AuditOutcome.Success)
            {
                Reason = failing == "audit" ? new string('r', 301) : null
            },
            TimeProvider.System);
        context.AppendEvent(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), Recovery("period-1"), TimeProvider.System);
        Task SaveAsync() => context.SaveChangesAsync(CancellationToken);
        if (failing == "nothing")
            await SaveAsync();
        else
            await Assert.ThrowsAsync<DbUpdateException>(SaveAsync);

        Assert.Equal(saved, await ScalarAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM jobs.effects), (SELECT count(*) FROM audit.records), (SELECT count(*) FROM jobs.outbox_messages))
            """));
    }

    [Fact]
    public async Task AnItemWaitsWithItsTypeAndPeriodAndIsDueAtOnce()
    {
        await PublishAsync(JobKind.Normal);

        Assert.Equal("jobs.requested.v1 period-1 0 true", await ScalarAsync(
            "SELECT concat_ws(' ', type, recovery_period, attempts, (next_attempt_at <= clock_timestamp())::text) FROM jobs.outbox_messages"));
    }

    [Fact]
    public async Task HandlingOneEventTwiceAtTheSameTimeChangesTheDatabaseOnce()
    {
        var id = await PublishAsync(JobKind.Wait);
        await using var first = new Worker(Database.Worker);
        await using var second = new Worker(Database.Worker);
        await using (await HoldJobsAsync())
        {
            await UntilJobsWaitAsync(1);
            await ExpireLeasesAsync();
            await UntilJobsWaitAsync(2);
        }

        // Both workers held the same event and continued together.
        await UntilAsync(Settled);
        await UntilAsync(() => Task.FromResult((first.Output + second.Output).Contains("held by another worker", StringComparison.Ordinal)),
            "the first worker to drop its result");
        Assert.Equal("processed 2", await StateAsync(id));
        Assert.Equal("job", await EffectsAsync(id));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OnlyTheWorkerThatHoldsTheLeaseCanFinishOrFailAnItem(bool fails)
    {
        var id = await PublishAsync(fails ? JobKind.WaitThenFail : JobKind.Wait);
        await using var worker = new Worker(Database.Worker);
        await using (await HoldJobsAsync())
        {
            await UntilJobsWaitAsync(1);
            await GiveLeaseAwayAsync();
        }

        await UntilAsync(() => Task.FromResult(worker.Output.Contains("held by another worker", StringComparison.Ordinal)), "the dropped result");
        Assert.Equal("waiting 1", await StateAsync(id));
        Assert.Equal("true", await ScalarAsync("SELECT (lease_until > clock_timestamp())::text FROM jobs.outbox_messages"));
    }

    [Fact]
    public async Task AWorkerThatLostItsLeaseMakesNoExternalCall()
    {
        await PublishAsync(JobKind.WaitThenCallOutside);
        await using var worker = new Worker(Database.Worker);
        await using (await HoldJobsAsync())
        {
            await UntilJobsWaitAsync(1);
            await GiveLeaseAwayAsync();
        }

        await UntilAsync(() => Task.FromResult(worker.Output.Contains("held by another worker", StringComparison.Ordinal)), "the dropped result");
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM jobs.external_calls"));
    }

    [Fact]
    public async Task FailuresAreRetriedAndStoredWithoutTheirMessages()
    {
        var failing = await PublishAsync(JobKind.Fail);
        var broken = await PublishAsync(JobKind.FailInDatabase);
        var refused = await PublishAsync(JobKind.FailForGood);
        var hanging = await PublishAsync(JobKind.Hang);
        // Exercise a retry and the final timeout without waiting through six identical timeouts.
        await ExecuteAsync($"UPDATE jobs.outbox_messages SET attempts = 6 WHERE id = '{hanging}'");
        var unknown = await PublishAsync(new JobUnknown(Guid.CreateVersion7()));
        var good = await PublishAsync(JobKind.Normal);

        // Long enough for the first event of a new worker, which is slow on a busy computer.
        await using var worker = new Worker(Database.Worker, new WorkerSettings { HandlerTimeout = TimeSpan.FromSeconds(1.5) });
        await UntilAsync(Settled, seconds: 40);

        Assert.Equal("failed 8 handler_failed InvalidOperationException", await StateAsync(failing));
        Assert.Equal("failed 8 handler_failed PostgresException 22P02", await StateAsync(broken));
        Assert.Equal("failed 1 refused", await StateAsync(refused));
        Assert.Equal("failed 8 timeout", await StateAsync(hanging));
        Assert.Equal("failed 8 unknown_type", await StateAsync(unknown));
        Assert.Equal("processed 1", await StateAsync(good));
        Assert.Contains("failed for good", worker.Output, StringComparison.Ordinal);
        Assert.DoesNotContain("marker-secret", worker.Output, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARetryWaitsForItsDelay()
    {
        var id = await PublishAsync(JobKind.Fail);
        await using var worker = BuildWorker(new WorkerSettings { RetryDelay = TimeSpan.FromMinutes(1) });
        await worker.StartAsync(CancellationToken);

        await UntilAsync("SELECT 'failed once' FROM jobs.outbox_messages WHERE error_code IS NOT NULL");
        await worker.StopAsync(CancellationToken);

        Assert.Equal("waiting 1 handler_failed InvalidOperationException", await StateAsync(id));
        Assert.Equal("true", await ScalarAsync("""
            SELECT (next_attempt_at - clock_timestamp() BETWEEN interval '40 seconds' AND interval '73 seconds')::text FROM jobs.outbox_messages
            """));
    }

    [Fact]
    public async Task ARetryRunsOnlyTheHandlerThatFailed()
    {
        var id = await PublishAsync(new JobSplit(Guid.CreateVersion7(), BadAttempts: 2, Crash: false));
        await ProcessPendingWorkAsync();

        Assert.Equal("processed 3", await StateAsync(id));
        Assert.Equal("first second", await EffectsAsync(id));
    }

    [Fact]
    public async Task AnOlderEventDoesNotReplaceNewerState()
    {
        var records = Enumerable.Range(0, 20).Select(_ => Guid.CreateVersion7()).ToList();
        // Newest first, so nearly every later event is out of date.
        for (var version = 5; version >= 1; version--)
        {
            foreach (var record in records)
                await PublishAsync(new JobVersioned(record, version));
        }

        await using var first = new Worker(Database.Worker);
        await using var second = new Worker(Database.Worker);
        await UntilAsync(Settled);

        Assert.Equal("100 0", await ScalarAsync(
            "SELECT count(processed_at) || ' ' || count(failed_at) FROM jobs.outbox_messages"));
        Assert.Equal("20 5 5", await ScalarAsync("SELECT count(*) || ' ' || min(version) || ' ' || max(version) FROM jobs.latest"));
    }

    /// <summary>
    /// With statistics from a nearly empty table, PostgreSQL can run the part that picks items once for each row.
    /// </summary>
    [Fact]
    public async Task AClaimKeepsToItsLimitWhenTheTableWasNearlyEmpty()
    {
        await PublishAsync(JobKind.Normal);
        await ExecuteAsync("UPDATE jobs.outbox_messages SET processed_at = now()");
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "VACUUM ANALYZE jobs.outbox_messages");
        for (var i = 0; i < 20; i++)
            await PublishAsync(JobKind.Wait);

        await using (await HoldJobsAsync())
        {
            await using var worker = new Worker(Database.Worker);
            await UntilAsync("SELECT 'claimed' FROM jobs.outbox_messages WHERE lease_until IS NOT NULL");
            Assert.Equal("4", await ScalarAsync("SELECT count(*)::text FROM jobs.outbox_messages WHERE lease_until IS NOT NULL"));
        }
    }

    [Fact]
    public async Task OnlyOldProcessedItemsAreDeleted()
    {
        var old = await PublishAsync(JobKind.Normal);
        var recent = await PublishAsync(JobKind.Normal);
        var failed = await PublishAsync(JobKind.Normal);
        var quarantined = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: "period-0");
        await ExecuteAsync($"""
            UPDATE jobs.outbox_messages SET occurred_at = now() - interval '30 days';
            UPDATE jobs.outbox_messages SET processed_at = now() - interval '7 days 1 minute' WHERE id = '{old}';
            UPDATE jobs.outbox_messages SET processed_at = now() - interval '6 days 23 hours' WHERE id = '{recent}';
            UPDATE jobs.outbox_messages SET failed_at = now() - interval '30 days' WHERE id = '{failed}';
            """);

        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'deleted' FROM jobs.outbox_messages HAVING count(*) < 4");
        await worker.StopAsync(CancellationToken);

        Assert.Equal(new[] { recent, failed, quarantined }.Order(), (await QueryAsync("SELECT id::text FROM jobs.outbox_messages")).Select(Guid.Parse).Order());
    }

    private Task ExpireLeasesAsync() => ExecuteAsync("UPDATE jobs.outbox_messages SET lease_until = clock_timestamp() - interval '1 second'");

    private Task GiveLeaseAwayAsync() => ExecuteAsync(
        "UPDATE jobs.outbox_messages SET lease_id = gen_random_uuid(), lease_until = clock_timestamp() + interval '1 hour'");
}
