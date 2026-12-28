using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Origin.BackgroundJobs.TestWorker;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Persistence;
using Origin.BuildingBlocks.Stages;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Outbox;

/// <summary>TF-10-TC07: operators find and replay work through the admin API, and a real worker then runs it.</summary>
public sealed class FailedWorkTests(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    private const string Reason = "Ticket 9: synthetic replay";

    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        await new JobsModule().MigrateAsync(Database.Migrator, CancellationToken);
        _api = Api();
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task TheListShowsFailedAndQuarantinedItemsWithoutTheirPayload()
    {
        var failed = await FailedAsync(JobKind.Normal);
        var quarantined = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: "period-0");
        var unlabelled = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: null);
        await PublishAsync(JobKind.Normal);
        var done = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: "period-0");
        await ExecuteAsync($"UPDATE jobs.outbox_messages SET processed_at = now() WHERE id = '{done}'");

        var page = await _operator.GetAsync("failed-work");

        var items = page.GetProperty("items").EnumerateArray().ToList();
        Assert.Equal([(unlabelled, "quarantined"), (quarantined, "quarantined"), (failed, "failed")],
            items.Select(item => (item.GetProperty("id").GetGuid(), item.Text("state")!)));
        Assert.All(items, item => Assert.Equal(
            ["attempts", "errorCode", "failedAt", "id", "module", "occurredAt", "state", "type"],
            item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)));
        Assert.Equal("jobs", items[2].Text("module"));
        Assert.Equal("jobs.requested.v1", items[2].Text("type"));
        Assert.Equal(8, items[2].GetProperty("attempts").GetInt32());
        Assert.Equal("timeout", items[2].Text("errorCode"));
        Assert.Null(page.Text("nextCursor"));
    }

    [Fact]
    public async Task PagesDoNotRepeatOrSkipItemsPublishedAtTheSameTime()
    {
        List<Guid> ids = [];
        for (var i = 0; i < 7; i++)
            ids.Add(await FailedAsync(JobKind.Normal));
        await ExecuteAsync("UPDATE jobs.outbox_messages SET occurred_at = now()");

        List<Guid> seen = [];
        string? cursor = null;
        do
        {
            var page = await _operator.GetAsync($"failed-work?limit=3{(cursor is null ? "" : $"&cursor={Uri.EscapeDataString(cursor)}")}");
            seen.AddRange(page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid()));
            cursor = page.Text("nextCursor");
        }
        while (cursor is not null);

        Assert.Equal(ids.OrderDescending(), seen);
        Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync("failed-work?limit=101"));
        Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync("failed-work?cursor=wrong"));
    }

    [Fact]
    public async Task AReplayedItemRunsAgainAndIsAudited()
    {
        var id = await FailedAsync(JobKind.Normal);

        await ReplayAsync(id);

        Assert.Equal("waiting 0", await StateAsync(id));
        Assert.Equal($"operator success outbox_item {id} module jobs {Reason}", await ScalarAsync("""
            SELECT concat_ws(' ', actor_type, outcome, target_type, target_id, scope_type, scope_id, reason)
            FROM audit.records WHERE action = 'work.replayed'
            """));
        await using var worker = new Worker(Database.Worker);
        await UntilAsync(Settled);
        Assert.Equal("processed 1", await StateAsync(id));
        Assert.Equal("job", await EffectsAsync(id));
    }

    [Fact]
    public async Task AReplaySkipsHandlersThatAlreadySucceeded()
    {
        var id = await PublishAsync(new JobSplit(Guid.CreateVersion7(), BadAttempts: 0, Crash: false));
        await ExecuteAsync($"INSERT INTO jobs.handler_receipts (event_id, handler) VALUES ('{id}', 'first')");
        await FailAsync(id);

        await ReplayAsync(id);

        await using var worker = new Worker(Database.Worker);
        await UntilAsync(Settled);
        Assert.Equal("processed 1", await StateAsync(id));
        Assert.Equal("second", await EffectsAsync(id));
    }

    [Fact]
    public async Task AReplayStillNeedsItsActivity()
    {
        var id = await FailedAsync(JobKind.NeedVisitorEvents);
        await using var worker = new Worker(Database.Worker);

        await ReplayAsync(id);
        await UntilAsync(Settled);
        Assert.Equal("failed 8 activity_unavailable", await StateAsync(id));

        await _operator.ApproveAsync("visitor_events");
        await ReplayAsync(id);
        await UntilAsync(Settled);
        Assert.Equal("processed 1", await StateAsync(id));
    }

    [Fact]
    public async Task AReplayMovesAQuarantinedItemToTheCurrentPeriod()
    {
        var id = await PublishAsync(new JobRequested(Guid.CreateVersion7(), JobKind.Normal), period: "period-0");

        await ReplayAsync(id);

        Assert.Equal("period-1", await ScalarAsync("SELECT recovery_period FROM jobs.outbox_messages"));
        await using var worker = new Worker(Database.Worker);
        await UntilAsync(Settled);
        Assert.Equal("processed 1", await StateAsync(id));
    }

    [Fact]
    public async Task OnlyOneOfTwoReplaysAtTheSameTimeSucceeds()
    {
        var id = await FailedAsync(JobKind.Normal);

        var responses = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => _operator.PostAsync(Path(id), new { reason = Reason })));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict, HttpStatusCode.Conflict, HttpStatusCode.Conflict],
            responses.Select(response => response.StatusCode).Order());
        Assert.Equal("1", await ReplaysAsync());
        foreach (var response in responses)
            response.Dispose();
    }

    [Fact]
    public async Task ItemsThatNeedNoReplayAndUnknownItemsAreRefused()
    {
        var waiting = await PublishAsync(JobKind.Normal);
        var done = await PublishAsync(JobKind.Normal);
        await ExecuteAsync($"UPDATE jobs.outbox_messages SET processed_at = now() WHERE id = '{done}'");
        var failed = await FailedAsync(JobKind.Normal);

        await RefusedAsync(HttpStatusCode.Conflict, "item_not_replayable", Path(waiting));
        await RefusedAsync(HttpStatusCode.Conflict, "item_not_replayable", Path(done));
        await RefusedAsync(HttpStatusCode.NotFound, "not_found", Path(Guid.CreateVersion7()));
        await RefusedAsync(HttpStatusCode.NotFound, "not_found", $"failed-work/other/{failed}/replay");
        await _operator.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", Path(failed), new { reason = "too short" });

        Assert.Equal("failed 8 timeout", await StateAsync(failed));
        Assert.Equal("0", await ReplaysAsync());
    }

    [Fact]
    public async Task NothingIsReplayedWithoutARecoveryPeriod()
    {
        var id = await FailedAsync(JobKind.Normal);
        await using var api = Api(builder => builder.UseSetting(RecoverySettings.PeriodKey, ""));
        var browser = await api.SignedInAsync(await api.EnrolledAsync("second@example.test"));

        await browser.RefusedAsync(HttpStatusCode.Conflict, "item_not_replayable", Path(id), new { reason = Reason });
    }

    [Fact]
    public async Task AReplayThatCannotBeAuditedDoesNotHappen()
    {
        var id = await FailedAsync(JobKind.Normal);
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "REVOKE INSERT ON audit.records FROM business_app");

        using var response = await _operator.PostAsync(Path(id), new { reason = Reason });

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal("failed 8 timeout", await StateAsync(id));
    }

    [Fact]
    public async Task AnAccountWithoutThePermissionsIsDenied()
    {
        var id = await FailedAsync(JobKind.Normal);
        await ExecuteAsync("DELETE FROM identity.user_roles");

        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("failed-work"));
        await RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Path(id));
        Assert.Equal("failed 8 timeout", await StateAsync(id));
    }

    /// <summary>The API with the test module's outbox, as if the module were in the product.</summary>
    private AdminApi Api(Action<IWebHostBuilder>? configure = null) => new(Database.App, configure: builder =>
    {
        builder.ConfigureTestServices(services => services
            .AddModuleDbContext<JobsDbContext>(
                new ConfigurationBuilder().AddInMemoryCollection([new("ConnectionStrings:businessdb", Database.App)]).Build(),
                JobsDbContext.Schema)
            .AddOutbox<JobsDbContext>());
        configure?.Invoke(builder);
    });

    private static string Path(Guid id) => $"failed-work/jobs/{id}/replay";

    private Task<JsonElement> ReplayAsync(Guid id) => _operator.ExpectAsync(HttpStatusCode.NoContent, Path(id), new { reason = Reason });

    private Task RefusedAsync(HttpStatusCode expected, string code, string path) =>
        _operator.RefusedAsync(expected, code, path, new { reason = Reason });

    private Task<string> ReplaysAsync() => ScalarAsync("SELECT count(*)::text FROM audit.records WHERE action = 'work.replayed'");

    private async Task<Guid> FailedAsync(JobKind kind)
    {
        var id = await PublishAsync(kind);
        await FailAsync(id);
        return id;
    }

    private Task FailAsync(Guid id) => ExecuteAsync(
        $"UPDATE jobs.outbox_messages SET failed_at = now(), attempts = 8, error_code = 'timeout' WHERE id = '{id}'");
}
