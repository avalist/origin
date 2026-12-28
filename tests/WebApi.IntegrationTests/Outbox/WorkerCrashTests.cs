using System.Globalization;
using System.Net;
using Npgsql;
using Origin.BackgroundJobs.TestWorker;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>TF-09 and TF-10: real worker processes that are killed, run together or lose the database.</summary>
[Trait("Category", "Crash")]
public sealed class WorkerCrashTests(DatabaseFixture database) : OutboxTest(database)
{
    /// <summary>Why items were retried, for the message of a failed test.</summary>
    private string _retries = "";

    private static readonly WorkerSettings ShortLease = new() { Lease = TimeSpan.FromSeconds(4), HandlerTimeout = TimeSpan.FromSeconds(1.9) };

    [Fact]
    public async Task ACrashBeforeTheHandlerRunsIsRepaired()
    {
        var id = await PublishAsync(JobKind.CrashOnce);

        Assert.Equal(1, await RunUntilSettledAsync());

        Assert.Equal("processed 2", await StateAsync(id));
        Assert.Equal("job", await EffectsAsync(id));
    }

    [Fact]
    public async Task ACrashAfterOneHandlerSavedDoesNotRepeatIt()
    {
        var id = await PublishAsync(new JobSplit(Guid.CreateVersion7(), BadAttempts: 1, Crash: true));

        Assert.Equal(1, await RunUntilSettledAsync());

        Assert.Equal("processed 2", await StateAsync(id));
        Assert.Equal("first second", await EffectsAsync(id));
    }

    [Fact]
    public async Task ACrashAfterAnExternalCallRepeatsTheCallButNotTheDatabaseChange()
    {
        var id = await PublishAsync(JobKind.CallOutsideAndCrashOnce);

        Assert.Equal(1, await RunUntilSettledAsync());

        Assert.Equal("job", await EffectsAsync(id));
        // Delivery is at least once: this is the duplicate that the specification accepts.
        Assert.Equal("2", await ScalarAsync("SELECT count(*)::text FROM jobs.external_calls"));
    }

    [Fact]
    public async Task ACrashBeforeTheResultIsRecordedDoesNotRepeatTheHandler()
    {
        var id = await PublishAsync(JobKind.CallOutside, workMs: 500);
        await using (var worker = new Worker(Database.Worker, ShortLease))
        {
            await UntilAsync("SELECT 'claimed' FROM jobs.outbox_messages WHERE attempts = 1");
            // The worker cannot record its result while this row is locked.
            await using var connection = new NpgsqlConnection(Database.App);
            await connection.OpenAsync(CancellationToken);
            await using var transaction = await connection.BeginTransactionAsync(CancellationToken);
            await using var command = new NpgsqlCommand("SELECT 1 FROM jobs.outbox_messages FOR UPDATE", connection, transaction);
            await command.ExecuteScalarAsync(CancellationToken);
            await UntilAsync("SELECT 'handled' FROM jobs.handler_receipts");
            await worker.KillAsync();
            // The server would still finish the statement that the dead worker had sent.
            await DatabaseFixture.ExecuteAsync(Database.Superuser,
                "SELECT pg_terminate_backend(pid, 5000) FROM pg_stat_activity WHERE usename = 'business_worker'");
        }

        Assert.StartsWith("waiting 1", await StateAsync(id), StringComparison.Ordinal);
        Assert.Equal(0, await RunUntilSettledAsync());

        Assert.Equal("processed 2", await StateAsync(id));
        Assert.Equal("job", await EffectsAsync(id));
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM jobs.external_calls"));
    }

    [Fact]
    public async Task AnItemThatAlwaysKillsTheWorkerFailsAndTheItemsBesideItFinish()
    {
        var killer = await PublishAsync(JobKind.Crash, workMs: 200);
        // Crash once alongside healthy jobs and once more on the final attempt.
        await ExecuteAsync($"UPDATE jobs.outbox_messages SET attempts = 6 WHERE id = '{killer}'");
        for (var i = 0; i < 3; i++)
            await PublishAsync(JobKind.Normal, workMs: 600);
        for (var i = 0; i < 20; i++)
            await PublishAsync(JobKind.Normal);

        Assert.Equal(2, await RunUntilSettledAsync());

        Assert.Equal("failed 8 worker_lost", await StateAsync(killer));
        Assert.Equal("23", await ScalarAsync("SELECT count(processed_at)::text FROM jobs.outbox_messages"));
        var most = await NumberAsync("SELECT max(attempts)::text FROM jobs.outbox_messages WHERE processed_at IS NOT NULL");
        Assert.True(most <= 2, $"An item beside it needed {most} attempts.\n{_retries}");
        Assert.Equal("23 23", await ScalarAsync("SELECT count(*) || ' ' || count(DISTINCT event_id) FROM jobs.effects"));
    }

    [Fact]
    public async Task TwoWorkersShareABacklogWithinTheirLimits()
    {
        for (var i = 0; i < 200; i++)
            await PublishAsync(JobKind.Normal, workMs: 50);

        await using var first = new Worker(Database.Worker);
        await using var second = new Worker(Database.Worker);
        var mostRunning = 0;
        var mostConnections = 0;
        await UntilAsync(async () =>
        {
            mostRunning = Math.Max(mostRunning, await NumberAsync("SELECT count(*)::text FROM jobs.outbox_messages WHERE lease_until IS NOT NULL"));
            mostConnections = Math.Max(mostConnections, await NumberAsync("SELECT count(*)::text FROM pg_stat_activity WHERE usename = 'business_worker'"));
            return (await QueryAsync(Settled)).Count > 0;
        }, "the backlog to finish", seconds: 40);

        Assert.InRange(mostRunning, 5, 8);
        Assert.InRange(mostConnections, 2, 20);
        Assert.Equal("200 200 2", await ScalarAsync(
            "SELECT concat_ws(' ', count(*), count(DISTINCT event_id), count(DISTINCT process_id)) FROM jobs.effects"));
        Assert.Equal("1", await ScalarAsync("SELECT max(attempts)::text FROM jobs.outbox_messages"));
    }

    [Fact]
    public async Task WorkContinuesAndHealthRecoversAfterTheDatabaseIsLost()
    {
        await using var worker = new Worker(Database.Worker);
        await UntilHealthAsync(worker, HttpStatusCode.OK);
        try
        {
            await DatabaseFixture.ExecuteAsync(Database.Superuser, """
                ALTER ROLE business_worker NOLOGIN;
                SELECT pg_terminate_backend(pid) FROM pg_stat_activity WHERE usename = 'business_worker';
                """);
            await UntilHealthAsync(worker, HttpStatusCode.ServiceUnavailable);
            Assert.Equal(HttpStatusCode.OK, await worker.StatusAsync("/alive"));
        }
        finally
        {
            await DatabaseFixture.ExecuteAsync(Database.Superuser, "ALTER ROLE business_worker LOGIN");
        }

        var id = await PublishAsync(JobKind.Normal);
        await UntilAsync(Settled);
        await UntilHealthAsync(worker, HttpStatusCode.OK);
        Assert.Equal("job", await EffectsAsync(id));
        Assert.False(worker.HasExited);
        Assert.Contains("could not complete a round", worker.Output, StringComparison.Ordinal);
    }

    /// <summary>Starts a new worker whenever the last one has crashed, as a host would. Returns the number of crashes.</summary>
    private async Task<int> RunUntilSettledAsync(int seconds = 30)
    {
        var crashes = 0;
        var worker = new Worker(Database.Worker, ShortLease);
        try
        {
            await UntilAsync(async () =>
            {
                if (worker.HasExited)
                {
                    crashes++;
                    KeepRetries(worker);
                    await worker.DisposeAsync();
                    worker = new Worker(Database.Worker, ShortLease);
                }

                return (await QueryAsync(Settled)).Count > 0;
            }, "every item to finish or fail", seconds);
        }
        finally
        {
            KeepRetries(worker);
            await worker.DisposeAsync();
        }

        return crashes;
    }

    private void KeepRetries(Worker worker) => _retries += string.Join('\n',
        worker.Output.Split('\n').Where(line => line.Contains("will be retried", StringComparison.Ordinal)).Append(""));

    private static Task UntilHealthAsync(Worker worker, HttpStatusCode expected) =>
        UntilAsync(async () => await worker.StatusAsync("/health") == expected, $"health {expected}");

    private async Task<int> NumberAsync(string sql) => int.Parse(await ScalarAsync(sql), CultureInfo.InvariantCulture);
}
