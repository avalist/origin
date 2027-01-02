using System.Diagnostics;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Npgsql;
using Origin.BackgroundJobs;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Engagement;
using Origin.Modules.Identity;
using Origin.Modules.Operations;
using Origin.Modules.Notification;
using Origin.Modules.Reporting;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.Common;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>Steps that publish events and watch what happens to them.</summary>
[Collection(Collections.Worker)]
public abstract class OutboxTest(DatabaseFixture database) : DatabaseTest(database)
{
    protected const string Settled = "SELECT 'done' WHERE NOT EXISTS (SELECT 1 FROM jobs.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)";

    private protected WebApplication BuildWorker(WorkerSettings? settings = null, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WorkerHost.CreateBuilder((settings ?? new WorkerSettings()).Arguments(Database.Worker),
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(),
                new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule(), new EngagementModule(), new JobsModule()]);
        configure?.Invoke(builder);
        return builder.BuildWorker();
    }

    private protected async Task ProcessPendingWorkAsync()
    {
        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Settled);
        await worker.StopAsync(CancellationToken);
    }

    /// <summary>Publishes as the API would, with its login.</summary>
    internal async Task<Guid> PublishAsync<TEvent>(TEvent integrationEvent, string? period = "period-1") where TEvent : IIntegrationEvent
    {
        await using var context = JobsDbContext.Create(Database.App);
        context.AppendEvent(integrationEvent, Recovery(period), TimeProvider.System);
        await context.SaveChangesAsync(CancellationToken);
        return Guid.Parse(Assert.Single(await QueryAsync(
            $"SELECT id::text FROM jobs.outbox_messages WHERE aggregate_id = '{integrationEvent.AggregateId}' AND aggregate_version = {integrationEvent.AggregateVersion}")));
    }

    internal Task<Guid> PublishAsync(JobKind kind, int workMs = 0) => PublishAsync(new JobRequested(Guid.CreateVersion7(), kind, workMs));

    protected static RecoverySettings Recovery(string? period) => RecoverySettings.Read(new ConfigurationBuilder()
        .AddInMemoryCollection(
        [
            new(RecoverySettings.EnvironmentKey, "test"), new(RecoverySettings.HoldKey, "off"), new(RecoverySettings.PeriodKey, period)
        ]).Build());

    protected Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);

    protected Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.App, sql);

    protected async Task<string> ScalarAsync(string sql) => Assert.Single(await QueryAsync(sql));

    /// <summary>Every table of every module with a row that contains the text, with or without the hyphens of an ID.</summary>
    private protected Task<IReadOnlyList<string>> TablesWithAsync(string text) => DatabaseFixture.QueryAsync(Database.Migrator, $"""
        SELECT schemaname || '.' || tablename FROM pg_tables
        WHERE schemaname NOT IN ('pg_catalog', 'information_schema') AND (xpath('/row/found/text()', query_to_xml(format(
            'SELECT count(*) AS found FROM %I.%I AS item WHERE replace(item::text, ''-'', '''') ILIKE ''%%{text.Replace("-", "", StringComparison.Ordinal)}%%''',
            schemaname, tablename), false, true, '')))[1]::text::int > 0
        ORDER BY 1
        """);

    /// <summary>For example <c>processed 1</c>, <c>failed 8 timeout</c> or <c>waiting 0</c>.</summary>
    protected Task<string> StateAsync(Guid eventId) => ScalarAsync($"""
        SELECT concat_ws(' ', CASE WHEN processed_at IS NOT NULL THEN 'processed' WHEN failed_at IS NOT NULL THEN 'failed' ELSE 'waiting' END,
            attempts, error_code) FROM jobs.outbox_messages WHERE id = '{eventId}'
        """);

    protected Task<string> EffectsAsync(Guid eventId) =>
        ScalarAsync($"SELECT coalesce(string_agg(handler, ' ' ORDER BY handler), '') FROM jobs.effects WHERE event_id = '{eventId}'");

    /// <summary>Waits until the query returns a row.</summary>
    protected Task UntilAsync(string sql, int seconds = 20) =>
        UntilAsync(async () => (await QueryAsync(sql)).Count > 0, sql, seconds);

    protected static async Task UntilAsync(Func<Task<bool>> condition, string what, int seconds = 20)
    {
        ArgumentNullException.ThrowIfNull(condition);
        var elapsed = Stopwatch.StartNew();
        while (!await condition())
        {
            Assert.True(elapsed.Elapsed < TimeSpan.FromSeconds(seconds), $"Still waiting for: {what}");
            await Task.Delay(25, CancellationToken);
        }
    }

    /// <summary>Holds back every job that waits for the test, until the result is disposed.</summary>
    protected async Task<IAsyncDisposable> HoldJobsAsync()
    {
        var connection = new NpgsqlConnection(Database.App);
        await connection.OpenAsync(CancellationToken);
        await using var command = new NpgsqlCommand($"SELECT pg_advisory_lock({JobHandler.TestLock})", connection);
        await command.ExecuteNonQueryAsync(CancellationToken);
        return new Hold(connection);
    }

    protected Task UntilJobsWaitAsync(int count) =>
        UntilAsync($"""
            SELECT 'waiting' FROM pg_locks WHERE locktype = 'advisory' AND NOT granted
                AND database = (SELECT oid FROM pg_database WHERE datname = current_database()) HAVING count(*) = {count}
            """);

    private sealed class Hold(NpgsqlConnection connection) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            // Closing would only return the connection, and its lock, to the pool.
            await using (var command = new NpgsqlCommand($"SELECT pg_advisory_unlock({JobHandler.TestLock})", connection))
                await command.ExecuteNonQueryAsync(CancellationToken.None);
            await connection.DisposeAsync();
        }
    }
}
