using System.Net;
using Microsoft.AspNetCore.Hosting;
using Npgsql;
using Origin.BuildingBlocks.Stages;
using Origin.WebApi.IntegrationTests.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Operations;

/// <summary>US-062: what operators can do and see through the admin API.</summary>
public sealed class StageControlTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task TheListShowsEveryActivityAndTheSettings()
    {
        var controls = await _operator.GetAsync("stage-controls");

        Assert.Equal("test", controls.Text("environment"));
        Assert.Equal("period-1", controls.Text("recoveryPeriod"));
        Assert.Equal("off", controls.Text("recoveryHold"));
        var activities = controls.GetProperty("activities").EnumerateArray().ToList();
        Assert.Equal(Activity.All.Select(activity => activity.Code), activities.Select(item => item.Text("activity")));
        Assert.All(activities, item =>
        {
            Assert.Equal("not_approved", item.Text("status"));
            Assert.Equal("not_approved", item.Text("denialReason"));
            Assert.Equal(0, item.GetProperty("version").GetInt32());
        });
    }

    [Fact]
    public async Task AnApprovalIsShownKeptInHistoryAndAudited()
    {
        await _operator.ApproveAsync("public_publishing", endsOn: new DateOnly(2030, 1, 31));

        var control = await _operator.ControlAsync("public_publishing");
        Assert.Equal("approved", control.Text("status"));
        Assert.Null(control.Text("denialReason"));
        Assert.Equal(1, control.GetProperty("version").GetInt32());

        var change = Assert.Single((await _operator.GetAsync("stage-controls/public_publishing/history"))
            .GetProperty("items").EnumerateArray());
        Assert.Equal("approved", change.Text("change"));
        foreach (var record in (System.Text.Json.JsonElement[])[control.GetProperty("approval"), change])
        {
            Assert.Equal("test", record.Text("environment"));
            Assert.Equal("period-1", record.Text("recoveryPeriod"));
            Assert.Equal(["L1", "L2"], record.GetProperty("gates").EnumerateArray().Select(gate => gate.GetString()));
            Assert.Equal("policy-1", record.Text("policyVersion"));
            Assert.Equal("Test Founder", record.Text("founderName"));
            Assert.Equal(Stages.AuthorizedOn, DateOnly.Parse(record.Text("authorizedOn")!, System.Globalization.CultureInfo.InvariantCulture));
            Assert.Equal("evidence-1", record.Text("evidenceReference"));
            Assert.Equal("2030-01-31", record.Text("endsOn"));
        }

        var operatorId = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, "SELECT id::text FROM identity.users"));
        Assert.Equal(operatorId, change.Text("operatorId"));
        Assert.Equal([$"stage.approved {operatorId} activity public_publishing success"], await AuditAsync());
    }

    [Fact]
    public async Task EachChangeIsShownKeptInHistoryAndAudited()
    {
        var brandId = await _operator.RegisterBrandAsync();
        await _operator.ApproveAsync("brand_onboarding", brandId: brandId);
        await _operator.PauseAsync("brand_onboarding", brandId);
        var paused = Assert.Single((await _operator.ControlAsync("brand_onboarding")).GetProperty("brands").EnumerateArray());
        await _operator.ReopenAsync("brand_onboarding", version: 2, brandId);
        await _operator.RevokeAsync("brand_onboarding", version: 3, brandId);
        var revoked = Assert.Single((await _operator.ControlAsync("brand_onboarding")).GetProperty("brands").EnumerateArray());

        Assert.Equal(brandId, paused.GetProperty("brandId").GetGuid());
        Assert.Equal("paused", paused.Text("status"));
        Assert.Equal("brand_paused", paused.Text("denialReason"));
        Assert.Equal(Stages.Reason, paused.GetProperty("pause").Text("reason"));
        Assert.Equal("revoked", revoked.Text("status"));
        Assert.Equal(4, revoked.GetProperty("version").GetInt32());

        Assert.Equal(["revoked 4", "reopened 3", "paused 2", "approved 1"], await HistoryAsync("brand_onboarding"));
        Assert.Equal(
            ["stage.approved", "stage.paused", "stage.reopened", "stage.revoked"],
            (await AuditAsync()).Select(record => record.Split(' ')[0]).Order(StringComparer.Ordinal));
        Assert.Equal([$"brand {brandId}"], await DatabaseFixture.QueryAsync(Database.App,
            "SELECT DISTINCT scope_type || ' ' || scope_id FROM audit.records WHERE action LIKE 'stage.%'"));
    }

    [Fact]
    public async Task PausingTwiceKeepsOnlyTheFirst()
    {
        await _operator.PauseAsync("visitor_events");
        await _operator.PauseAsync("visitor_events");

        Assert.Equal(["paused 1"], await HistoryAsync("visitor_events"));
        Assert.Single(await AuditAsync());
    }

    [Theory]
    [InlineData("complaint_access")]
    [InlineData("appeal_access")]
    public async Task PausingCaseAccessNeedsAnAlternateChannel(string activity)
    {
        var path = Stages.Path(activity, "pause");
        foreach (var channel in (string?[])[null, "  "])
        {
            var problem = await _operator.ExpectAsync(HttpStatusCode.BadRequest, path, Stages.Pausing(alternateChannel: channel));
            var error = Assert.Single(problem.GetProperty("errors").GetProperty("alternateChannel").EnumerateArray());
            Assert.Equal("alternate_channel_required", error.Text("code"));
            Assert.Contains("safe channel", error.Text("message"), StringComparison.Ordinal);
        }

        Assert.Equal("not_approved", (await _operator.ControlAsync(activity)).Text("status"));
        await _operator.PauseAsync(activity, alternateChannel: "Synthetic phone line");
        Assert.Equal("Synthetic phone line", (await _operator.ControlAsync(activity)).GetProperty("pause").Text("alternateChannel"));
    }

    [Fact]
    public async Task ReopeningNeedsTheFoundersNameDateAndEvidence()
    {
        await _operator.PauseAsync("visitor_events");
        var path = Stages.Path("visitor_events", "reopen");

        var problem = await _operator.ExpectAsync(HttpStatusCode.BadRequest, path, new { version = 1, reason = Stages.Reason });

        Assert.Equal(["authorizedOn", "evidenceReference", "founderName"],
            problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal("paused", (await _operator.ControlAsync("visitor_events")).Text("status"));
    }

    [Fact]
    public async Task InvalidChangesAreRefusedAndSaveNothing()
    {
        var brandId = await _operator.RegisterBrandAsync();
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(2);
        var valid = new
        {
            version = 0, gates = (string[])["L1"], policyVersion = "policy-1", founderName = "Test Founder",
            authorizedOn = Stages.AuthorizedOn, evidenceReference = "evidence-1"
        };
        var brandless = new { brandId, reason = Stages.Reason };
        (string Change, object Body, string Field)[] cases =
        [
            ("approve", new { valid.version, valid.policyVersion, valid.founderName, valid.authorizedOn, valid.evidenceReference }, "gates"),
            ("approve", new { valid.version, gates = (string[])["L3"], valid.policyVersion, valid.founderName, valid.authorizedOn, valid.evidenceReference }, "gates"),
            ("approve", new { valid.version, gates = (string[])["L1", "L1"], valid.policyVersion, valid.founderName, valid.authorizedOn, valid.evidenceReference }, "gates"),
            ("approve", new { valid.version, valid.gates, valid.founderName, valid.authorizedOn, valid.evidenceReference }, "policyVersion"),
            ("approve", new { valid.version, valid.gates, valid.policyVersion, valid.founderName, authorizedOn = tomorrow, valid.evidenceReference }, "authorizedOn"),
            ("approve", new { valid.version, valid.gates, valid.policyVersion, valid.founderName, valid.authorizedOn, valid.evidenceReference, endsOn = Stages.AuthorizedOn.AddDays(-1) }, "endsOn"),
            ("approve", new { valid.version, valid.gates, valid.policyVersion, founderName = "a\0b", valid.authorizedOn, valid.evidenceReference }, "founderName"),
            ("pause", brandless, "brandId"),
            ("pause", new { reason = "too short" }, "reason"),
            ("pause", new { reason = new string('r', 301) }, "reason"),
            ("revoke", new { version = 0 }, "reason")
        ];

        foreach (var (change, body, field) in cases)
        {
            var problem = await _operator.ExpectAsync(HttpStatusCode.BadRequest, Stages.Path("visitor_events", change), body);
            Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        }

        Assert.Empty(await HistoryAsync("visitor_events"));
    }

    [Theory]
    [InlineData("campaign")]
    [InlineData("commerce")]
    [InlineData("Visitor_Events")]
    public async Task AnUnknownActivityDoesNotExist(string activity)
    {
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "activity_unknown", Stages.Path(activity, "approve"), Stages.Approval());
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "activity_unknown", Stages.Path(activity, "pause"), Stages.Pausing());
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "activity_unknown", Stages.Path(activity, "reopen"), Stages.Reopening(0));
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "activity_unknown", Stages.Path(activity, "revoke"), Stages.Revoking(0));
        Assert.Equal(HttpStatusCode.NotFound, await _operator.StatusAsync($"stage-controls/{activity}/history"));
    }

    [Fact]
    public async Task ASignedInAccountWithoutThePermissionIsDenied()
    {
        await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM identity.user_roles");

        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("stage-controls"));
        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("stage-controls/visitor_events/history"));
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Stages.Path("visitor_events", "approve"), Stages.Approval());
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Stages.Path("visitor_events", "pause"), Stages.Pausing());
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Stages.Path("visitor_events", "reopen"), Stages.Reopening(0));
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", Stages.Path("visitor_events", "revoke"), Stages.Revoking(0));
        Assert.Equal(["0"], await DatabaseFixture.QueryAsync(Database.App, "SELECT count(*)::text FROM operations.stage_states"));
    }

    [Fact]
    public async Task AChangeFromAnOldPageIsRefusedAndTheActivityStaysPaused()
    {
        await _operator.ApproveAsync("visitor_events");
        var other = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        await other.PauseAsync("visitor_events");

        await _operator.RefusedAsync(HttpStatusCode.Conflict, "stage_changed", Stages.Path("visitor_events", "approve"), Stages.Approval(1));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "stage_changed", Stages.Path("visitor_events", "reopen"), Stages.Reopening(1));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "stage_changed", Stages.Path("visitor_events", "revoke"), Stages.Revoking(1));

        Assert.Equal("paused", (await _operator.ControlAsync("visitor_events")).Text("status"));
        Assert.Equal(["paused 2", "approved 1"], await HistoryAsync("visitor_events"));
    }

    [Fact]
    public async Task ReopeningOrRevokingNothingIsRefused()
    {
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "stage_changed", Stages.Path("visitor_events", "reopen"), Stages.Reopening(0));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "stage_changed", Stages.Path("visitor_events", "revoke"), Stages.Revoking(0));
        Assert.Empty(await HistoryAsync("visitor_events"));
    }

    [Theory]
    [InlineData(true)] // The other change updates the row.
    [InlineData(false)] // The other change adds the row.
    public async Task APauseSucceedsAndAnApprovalIsRefusedWhenAnotherChangeIsBeingSaved(bool exists)
    {
        if (exists)
        {
            await _operator.ApproveAsync("visitor_events");
            await _operator.ApproveAsync("consumer_accounts");
        }

        var version = exists ? 1 : 0;
        using (var pause = await WhileAnotherChangeIsSavedAsync("visitor_events", exists, "pause", Stages.Pausing()))
            Assert.Equal(HttpStatusCode.NoContent, pause.StatusCode);
        Assert.Equal("paused", (await _operator.ControlAsync("visitor_events")).Text("status"));

        using var approval = await WhileAnotherChangeIsSavedAsync("consumer_accounts", exists, "approve", Stages.Approval(version));
        Assert.Equal(HttpStatusCode.Conflict, approval.StatusCode);
        Assert.Equal(version, (await HistoryAsync("consumer_accounts")).Count);
    }

    [Fact]
    public async Task NothingIsSavedWhenTheAuditRecordCannotBe()
    {
        await _operator.ApproveAsync("visitor_events");
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "REVOKE INSERT ON audit.records FROM business_app");

        await _operator.ExpectAsync(HttpStatusCode.InternalServerError, Stages.Path("visitor_events", "pause"), Stages.Pausing());

        Assert.Equal("approved", (await _operator.ControlAsync("visitor_events")).Text("status"));
        Assert.Equal(["approved 1"], await HistoryAsync("visitor_events"));
    }

    [Fact]
    public async Task HistoryIsPagedNewestFirstAndCanBeLimitedToOneBrand()
    {
        var brandId = await _operator.RegisterBrandAsync();
        await _operator.ApproveAsync("brand_onboarding");
        _api.Clock.Advance(TimeSpan.FromSeconds(1));
        await _operator.ApproveAsync("brand_onboarding", brandId: brandId);
        _api.Clock.Advance(TimeSpan.FromSeconds(1));
        await _operator.PauseAsync("brand_onboarding");

        var first = await _operator.GetAsync("stage-controls/brand_onboarding/history?limit=2");
        var second = await _operator.GetAsync($"stage-controls/brand_onboarding/history?limit=2&cursor={first.Text("nextCursor")}");
        var brand = await _operator.GetAsync($"stage-controls/brand_onboarding/history?brandId={brandId}");

        Assert.Equal(["paused", "approved"], first.GetProperty("items").EnumerateArray().Select(item => item.Text("change")));
        Assert.Single(second.GetProperty("items").EnumerateArray());
        Assert.Null(second.Text("nextCursor"));
        Assert.Equal(brandId, Assert.Single(brand.GetProperty("items").EnumerateArray()).GetProperty("brandId").GetGuid());
        foreach (var query in (string[])["limit=0", "limit=101", "cursor=nonsense"])
            Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync($"stage-controls/brand_onboarding/history?{query}"));
    }

    [Theory]
    [InlineData("UPDATE operations.stage_history SET reason = 'changed'")]
    [InlineData("DELETE FROM operations.stage_history")]
    [InlineData("TRUNCATE operations.stage_history")]
    public async Task TheApiRoleCannotAlterHistory(string sql)
    {
        await _operator.PauseAsync("visitor_events");

        var exception = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(Database.App, sql));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, exception.SqlState);
        Assert.Equal(["paused 1"], await HistoryAsync("visitor_events"));
    }

    [Fact]
    public async Task DuringAHoldOperatorsCanStillSignInReadPauseAndApprove()
    {
        await using var held = new AdminApi(Database.App, _api.Clock, builder => builder.UseSetting(RecoverySettings.HoldKey, "on"));
        var browser = await held.SignedInAsync(await held.EnrolledAsync("second@example.test"));

        await browser.ApproveAsync("visitor_events");
        await browser.PauseAsync("consumer_accounts");

        Assert.Equal("on", (await browser.GetAsync("stage-controls")).Text("recoveryHold"));
        var control = await browser.ControlAsync("visitor_events");
        Assert.Equal("approved", control.Text("status"));
        Assert.Equal("recovery_hold", control.Text("denialReason"));
        // The instance without the hold shows that the approval takes effect when the hold ends.
        Assert.Null((await _operator.ControlAsync("visitor_events")).Text("denialReason"));
    }

    [Fact]
    public async Task WithoutAnEnvironmentOperatorsCanPauseButNotApprove()
    {
        await using var unset = new AdminApi(Database.App, _api.Clock, builder => builder.UseSetting(RecoverySettings.EnvironmentKey, ""));
        var browser = await unset.SignedInAsync(await unset.EnrolledAsync("second@example.test"));

        await browser.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", Stages.Path("visitor_events", "approve"), Stages.Approval());
        await browser.PauseAsync("visitor_events");

        var controls = await browser.GetAsync("stage-controls");
        Assert.Equal("invalid", controls.Text("recoveryHold"));
        Assert.Null(controls.Text("environment"));
        Assert.Equal("settings_invalid", (await browser.ControlAsync("visitor_events")).Text("denialReason"));
    }

    /// <summary>Holds a change open, waits until the request is blocked behind it, and then commits it.</summary>
    private async Task<HttpResponseMessage> WhileAnotherChangeIsSavedAsync(string activity, bool exists, string change, object body)
    {
        await using var connection = new NpgsqlConnection(Database.App);
        await connection.OpenAsync(CancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(CancellationToken);
        await using var command = new NpgsqlCommand(exists
            ? "UPDATE operations.stage_states SET version = version + 1 WHERE activity = @activity"
            : "INSERT INTO operations.stage_states (id, activity, version) VALUES (gen_random_uuid(), @activity, 1)",
            connection, transaction);
        command.Parameters.AddWithValue("activity", activity);
        Assert.Equal(1, await command.ExecuteNonQueryAsync(CancellationToken));

        var request = _operator.PostAsync(Stages.Path(activity, change), body);
        var started = System.Diagnostics.Stopwatch.StartNew();
        while ((await DatabaseFixture.QueryAsync(Database.App,
            $"SELECT 'waiting' FROM pg_stat_activity WHERE {connection.ProcessID} = ANY(pg_blocking_pids(pid))")).Count == 0)
        {
            Assert.False(request.IsCompleted, "The request did not wait for the other change.");
            Assert.True(started.Elapsed < TimeSpan.FromSeconds(10), "The request did not block on the test transaction.");
            await Task.Delay(20, CancellationToken);
        }

        await transaction.CommitAsync(CancellationToken);
        return await request;
    }

    private async Task<List<string>> HistoryAsync(string activity) =>
        [.. (await _operator.GetAsync($"stage-controls/{activity}/history")).GetProperty("items").EnumerateArray()
            .OrderByDescending(item => item.GetProperty("version").GetInt32())
            .Select(item => $"{item.Text("change")} {item.GetProperty("version").GetInt32()}")];

    private Task<IReadOnlyList<string>> AuditAsync() => DatabaseFixture.QueryAsync(Database.App, """
        SELECT concat_ws(' ', action, actor_id, target_type, target_id, outcome) FROM audit.records
        WHERE action LIKE 'stage.%' ORDER BY occurred_at
        """);
}
