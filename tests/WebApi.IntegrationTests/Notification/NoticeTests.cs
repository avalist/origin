using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BackgroundJobs;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Operations;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>TF-13: from a pause in the admin API, through the real worker, to notices and emails.</summary>
public sealed class NoticeTests(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    private const string Done = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM operations.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL
            UNION ALL SELECT 1 FROM notification.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)
        """;

    // Mailpit is shared, so each test has its own addresses.
    private readonly string _run = Guid.NewGuid().ToString("N");
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    private string First => $"first-{_run}@example.test";

    private string Second => $"second-{_run}@example.test";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync(First));
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task APauseAndAReopeningReachEveryActiveOperatorOnce()
    {
        await _api.AddAsync(Second); // Active, although setup is not finished.
        var revoked = $"revoked-{_run}@example.test";
        await _api.AddAsync(revoked);
        await RevokeAsync(revoked);
        var brandId = await _operator.RegisterBrandAsync();
        await _operator.ApproveAsync("public_publishing", brandId: brandId);
        await _operator.PauseAsync("public_publishing", brandId);
        await _operator.PauseAsync("public_publishing", brandId); // Changes nothing, so it tells nobody.
        await _operator.ReopenAsync("public_publishing", version: 2, brandId);

        await using (var worker = Build(SmtpArguments()))
        {
            await worker.StartAsync(CancellationToken);
            await UntilAsync(Done);
            // The same events arrive a second time.
            await ExecuteAsync("UPDATE operations.outbox_messages SET processed_at = NULL");
            await ExecuteAsync("UPDATE notification.outbox_messages SET processed_at = NULL");
            await UntilAsync(Done);
            await worker.StopAsync(CancellationToken);
        }

        Assert.Equal("4 4 4", await ScalarAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM notification.notices), (SELECT count(*) FROM notification.emails),
                (SELECT count(*) FROM notification.email_attempts WHERE result = 'accepted'))
            """));
        Assert.Empty(await Mailbox.ReadAsync(Database.Mailpit, revoked));
        foreach (var address in (string[])[First, Second])
        {
            var messages = await Mailbox.ReadAsync(Database.Mailpit, address);
            Assert.Equal(
                ["ยกเลิกการหยุดกิจกรรมแล้ว: การเผยแพร่ต่อสาธารณะ (เฉพาะแบรนด์หนึ่ง)", "หยุดกิจกรรมชั่วคราว: การเผยแพร่ต่อสาธารณะ (เฉพาะแบรนด์หนึ่ง)"],
                messages.Select(message => message.GetProperty("Subject").GetString()).Order(StringComparer.Ordinal));
            foreach (var message in messages)
                AssertNoDetails(await Mailbox.RawAsync(Database.Mailpit, message) + message.GetRawText(), brandId);
        }

        var notices = (await _operator.GetAsync("notices")).GetRawText();
        Assert.Contains("การเผยแพร่ต่อสาธารณะ", JsonElement.Parse(notices).GetProperty("items")[0].Text("title"), StringComparison.Ordinal);
        AssertNoDetails(notices, brandId);
        AssertNoDetails(string.Join('\n', await QueryAsync("""
            SELECT payload::text FROM operations.outbox_messages UNION ALL SELECT payload::text FROM notification.outbox_messages
            UNION ALL SELECT to_jsonb(n)::text FROM notification.notices n
            """)), brandId);
    }

    [Fact]
    public async Task OperatorsSeeAndMarkOnlyTheirOwnNotices()
    {
        var other = await _api.SignedInAsync(await _api.EnrolledAsync(Second));
        foreach (var activity in (string[])["visitor_events", "consumer_accounts", "brand_onboarding"])
            await _operator.PauseAsync(activity);
        await RunAsync();
        await ExecuteAsync("UPDATE notification.notices SET occurred_at = now()"); // Pages must not skip equal times.

        List<JsonElement> mine = [];
        string? cursor = null;
        do
        {
            var page = await _operator.GetAsync($"notices?limit=2{(cursor is null ? "" : $"&cursor={Uri.EscapeDataString(cursor)}")}");
            mine.AddRange(page.GetProperty("items").EnumerateArray());
            cursor = page.Text("nextCursor");
        }
        while (cursor is not null);

        var theirs = (await other.GetAsync("notices")).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, mine.Select(Id).Distinct().Count());
        Assert.Equal(3, mine.Count);
        Assert.Empty(mine.Select(Id).Intersect(theirs.Select(Id)));
        Assert.All(mine, item => Assert.Equal(["body", "id", "occurredAt", "readAt", "title"],
            item.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal)));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"notices/{Id(mine[0])}/read");
        var firstRead = await ReadAtAsync(Id(mine[0]));
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"notices/{Id(mine[0])}/read");
        Assert.NotNull(firstRead);
        Assert.Equal(firstRead, await ReadAtAsync(Id(mine[0])));
        Assert.Null(await ReadAtAsync(Id(mine[1])));

        await _operator.RefusedAsync(HttpStatusCode.NotFound, "not_found", $"notices/{Id(theirs[0])}/read");
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "not_found", $"notices/{Guid.CreateVersion7()}/read");
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM notification.notices WHERE read_at IS NOT NULL"));
        Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync("notices?limit=101"));
        Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync("notices?cursor=wrong"));

        await ExecuteAsync("DELETE FROM identity.user_roles");
        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("notices"));
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", $"notices/{Id(mine[1])}/read");
    }

    [Fact]
    public async Task AnOldNoticeReadsTheSameAfterItsTemplateChanges()
    {
        await _operator.PauseAsync("visitor_events");
        await RunAsync();
        var before = (await _operator.GetAsync("notices")).GetProperty("items")[0];
        var newer = new NoticeTemplates(
            [.. NoticeTemplates.Current, new NoticeTemplate(NoticeTemplates.ActivityPaused, 2, _ => new NoticeText("version two", ["new"]))]);
        await using var api = new AdminApi(Database.App, _api.Clock, builder =>
            builder.ConfigureTestServices(services => services.AddSingleton(newer)));
        var browser = await api.SignedInAsync(await api.EnrolledAsync(Second));

        await browser.PauseAsync("consumer_accounts");
        await RunAsync(configure: builder => builder.Services.AddSingleton(newer));

        Assert.Equal("version two", (await browser.GetAsync("notices")).GetProperty("items")[0].Text("title"));
        await ExecuteAsync("UPDATE notification.notices SET account_id = (SELECT id FROM identity.users WHERE email LIKE 'second-%') WHERE template_version = 1");
        var after = (await browser.GetAsync("notices")).GetProperty("items").EnumerateArray().Single(item => Id(item) == Id(before));
        Assert.Equal(before.GetRawText(), after.GetRawText());
    }

    [Fact]
    public void TheFirstTemplatesReadLikeThis()
    {
        var templates = new NoticeTemplates(NoticeTemplates.Current);
        var notice = new Notice
        {
            Id = Guid.Empty, EventId = Guid.Empty, AccountId = Guid.Empty, TemplateKey = NoticeTemplates.ActivityPaused, TemplateVersion = 1,
            // Already the next day, and the next year, in Thailand.
            Activity = "complaint_access", IsForOneBrand = false, OccurredAt = new DateTimeOffset(2026, 12, 31, 18, 5, 0, TimeSpan.Zero)
        };

        var paused = templates.Write(notice);
        var reopened = templates.Write(notice with { TemplateKey = NoticeTemplates.ActivityReopened });

        Assert.Equal("หยุดกิจกรรมชั่วคราว: ช่องทางร้องเรียน", paused.Title);
        Assert.Equal(
            ["กิจกรรม “ช่องทางร้องเรียน” ถูกหยุดชั่วคราวเมื่อ 1 มกราคม 2570 เวลา 01:05 น.", "ดูสถานะล่าสุดและรายละเอียดได้ในพอร์ทัลผู้ดูแลระบบ"],
            paused.Paragraphs);
        Assert.Equal("ยกเลิกการหยุดกิจกรรมแล้ว: ช่องทางร้องเรียน", reopened.Title);
        Assert.Equal("การหยุดกิจกรรม “ช่องทางร้องเรียน” ถูกยกเลิกเมื่อ 1 มกราคม 2570 เวลา 01:05 น.", reopened.Paragraphs[0]);
        // Every activity that can be paused has a name.
        Assert.All(BuildingBlocks.Stages.Activity.All, activity =>
            Assert.NotEmpty(templates.Write(notice with { Activity = activity.Code }).Title));
    }

    [Fact]
    public async Task EveryAttemptIsRecordedAndAnAcceptedEmailIsNotSentAgain()
    {
        var sender = new TestSender((_, attempt) => attempt switch
        {
            1 => new EmailOutcome(EmailAttemptResult.TemporaryFailure, "smtp_451"),
            2 => throw new InvalidOperationException("marker-from-provider"),
            3 => new EmailOutcome(EmailAttemptResult.Unknown, "timeout"),
            _ => new EmailOutcome(EmailAttemptResult.Accepted, "smtp_250")
        });
        await _operator.PauseAsync("visitor_events");

        await RunAsync(sender);
        // As if the worker had stopped after the server took the message and before the event was marked as handled.
        await ExecuteAsync("DELETE FROM notification.handler_receipts; UPDATE notification.outbox_messages SET processed_at = NULL");
        await RunAsync(sender);

        Assert.Equal(["temporary_failure smtp_451 ended", "started", "unknown timeout ended", "accepted smtp_250 ended"], await QueryAsync("""
            SELECT concat_ws(' ', result, code, CASE WHEN ended_at >= started_at THEN 'ended' END)
            FROM notification.email_attempts ORDER BY started_at, id
            """));
        Assert.Equal(4, sender.Sent.Count);
        Assert.Single(sender.Sent.Select(message => message.Id).Distinct());
        Assert.DoesNotContain("example.test", string.Join('\n', await QueryAsync("""
            SELECT to_jsonb(row)::text FROM notification.email_attempts row UNION ALL SELECT to_jsonb(row)::text FROM notification.emails row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.notices row UNION ALL SELECT to_jsonb(row)::text FROM notification.outbox_messages row
            """)), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ARejectedEmailFailsAloneAndCanBeReplayed()
    {
        await _api.AddAsync(Second);
        var isRefused = true;
        var sender = new TestSender((message, _) => isRefused && message.To == Second
            ? new EmailOutcome(EmailAttemptResult.Rejected, "smtp_550")
            : new EmailOutcome(EmailAttemptResult.Accepted, "smtp_250"));
        await _operator.PauseAsync("visitor_events");

        await RunAsync(sender);

        Assert.NotEqual(JsonValueKind.Null, (await _operator.ControlAsync("visitor_events")).GetProperty("pause").ValueKind);
        Assert.Equal("2", await ScalarAsync("SELECT count(*)::text FROM notification.notices"));
        Assert.Equal([First, Second], sender.Sent.Select(message => message.To).Order(StringComparer.Ordinal));
        var failed = Assert.Single((await _operator.GetAsync("failed-work")).GetProperty("items").EnumerateArray());
        Assert.Equal(("notification", "notification.email_requested.v1", "failed", "smtp_550", 1),
            (failed.Text("module"), failed.Text("type"), failed.Text("state"), failed.Text("errorCode"), failed.GetProperty("attempts").GetInt32()));

        isRefused = false;
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"failed-work/notification/{Id(failed)}/replay", new { reason = Stages.Reason });
        await RunAsync(sender);

        Assert.Equal([First, Second, Second], sender.Sent.Select(message => message.To).Order(StringComparer.Ordinal));
        Assert.Empty((await _operator.GetAsync("failed-work")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task FailedWorkOfTwoModulesIsOneListInOrder()
    {
        await _operator.PauseAsync("visitor_events");
        await _operator.PauseAsync("consumer_accounts");
        await RunAsync(new TestSender((_, _) => new EmailOutcome(EmailAttemptResult.Rejected, "smtp_550")));
        await ExecuteAsync("UPDATE operations.outbox_messages SET processed_at = NULL, failed_at = now(), error_code = 'timeout'");
        // Alternates between the modules, and the last two share one time.
        await ExecuteAsync("""
            WITH numbered AS (SELECT id, row_number() OVER (ORDER BY id) AS place FROM operations.outbox_messages)
            UPDATE operations.outbox_messages item SET occurred_at = '2026-01-01Z'::timestamptz + (2 * place) * interval '1 minute'
            FROM numbered WHERE numbered.id = item.id;
            WITH numbered AS (SELECT id, row_number() OVER (ORDER BY id) AS place FROM notification.outbox_messages)
            UPDATE notification.outbox_messages item SET occurred_at = '2026-01-01Z'::timestamptz + (2 * place + (place % 2)) * interval '1 minute'
            FROM numbered WHERE numbered.id = item.id
            """);
        var expected = await QueryAsync("""
            SELECT id::text FROM (SELECT id, occurred_at FROM operations.outbox_messages
                UNION ALL SELECT id, occurred_at FROM notification.outbox_messages) item ORDER BY occurred_at DESC, id DESC
            """);

        foreach (var limit in (int[])[1, 3])
        {
            List<string> seen = [];
            List<string> modules = [];
            string? cursor = null;
            do
            {
                var page = await _operator.GetAsync($"failed-work?limit={limit}{(cursor is null ? "" : $"&cursor={Uri.EscapeDataString(cursor)}")}");
                seen.AddRange(page.GetProperty("items").EnumerateArray().Select(item => Id(item).ToString()));
                modules.AddRange(page.GetProperty("items").EnumerateArray().Select(item => item.Text("module")!));
                cursor = page.Text("nextCursor");
            }
            while (cursor is not null);

            Assert.Equal(expected, seen);
            Assert.Equal(2, modules.Count(module => module == "operations"));
            Assert.Equal(2, modules.Count(module => module == "notification"));
        }
    }

    [Fact]
    public async Task AnOperatorRevokedBeforeSendingGetsNoEmail()
    {
        await _api.AddAsync(Second);
        var isRevoked = new TaskCompletionSource();
        var sender = new TestSender((message, _) =>
        {
            if (message.To == First)
                return new EmailOutcome(EmailAttemptResult.Accepted, "smtp_250");

            // The first attempt fails, and the operator is revoked before the second one.
            isRevoked.Task.Wait(CancellationToken);
            return new EmailOutcome(EmailAttemptResult.TemporaryFailure, "smtp_451");
        });
        await _operator.PauseAsync("visitor_events");
        await using var worker = Build(TestArguments, builder => Use(builder, sender));
        await worker.StartAsync(CancellationToken);
        await UntilAsync(() => Task.FromResult(sender.Sent.Any(message => message.To == Second)), "the first attempt");

        await RevokeAsync(Second);
        isRevoked.SetResult();
        await UntilAsync(Done);
        await worker.StopAsync(CancellationToken);

        Assert.Single(sender.Sent, message => message.To == Second);
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM notification.emails WHERE skipped_at IS NOT NULL"));
        Assert.Empty((await _operator.GetAsync("failed-work")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task WithoutAProviderNoticesWorkAndNoEmailIsKept()
    {
        await _operator.PauseAsync("visitor_events");

        await RunAsync();

        Assert.Single((await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray());
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM notification.emails"));
    }

    [Fact]
    public async Task NoAddressOrServerReplyReachesTelemetryOrStorage()
    {
        using var sink = new OtlpSink();
        using var server = new FakeSmtpServer(SmtpFault.UnknownUser);
        await _operator.PauseAsync("visitor_events");
        await using (var worker = Build(
                         [.. SmtpArguments(server.Port), $"--OTEL_EXPORTER_OTLP_ENDPOINT={sink.Endpoint}", "--OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf",
                             "--Logging:LogLevel:Default=Trace"]))
        {
            await worker.StartAsync(CancellationToken);
            await UntilAsync(Done);
            await worker.StopAsync(CancellationToken);
            Assert.True(worker.Services.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        }

        // The server did see the address and repeated it in its refusal.
        Assert.Contains(server.Received, line => line.Contains(First, StringComparison.Ordinal));
        Assert.Contains("origin.email.attempts", sink.Received("metrics"), StringComparison.Ordinal);
        Assert.Contains("notification.email_requested.v1", sink.Received("traces"), StringComparison.Ordinal);
        Assert.Contains("smtp_550", sink.Received("logs"), StringComparison.Ordinal);
        var stored = string.Join('\n', await QueryAsync("""
            SELECT to_jsonb(row)::text FROM notification.email_attempts row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.outbox_messages row
            """));
        foreach (var text in (string[])[sink.Received("traces"), sink.Received("logs"), sink.Received("metrics"), stored])
        {
            Assert.DoesNotContain(_run, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("no such user", text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("หยุดกิจกรรม", text, StringComparison.Ordinal);
        }
    }

    private static string[] TestArguments => ["--Email:Provider=test"];

    private static Guid Id(JsonElement item) => item.GetProperty("id").GetGuid();

    private static void AssertNoDetails(string text, Guid brandId)
    {
        foreach (var detail in (string[])[Stages.Reason, "synthetic change", "Test Founder", "evidence-", "policy-1", brandId.ToString(), brandId.ToString("N")])
            Assert.DoesNotContain(detail, text, StringComparison.OrdinalIgnoreCase);
    }

    private static void Use(WebApplicationBuilder builder, IEmailSender sender) =>
        builder.Services.AddKeyedSingleton(TestSender.Name, sender);

    private string[] SmtpArguments(int? port = null) =>
    [
        "--Email:Provider=smtp", "--Email:Smtp:Host=127.0.0.1", $"--Email:Smtp:Port={port ?? Database.Smtp.Port}", "--Email:Smtp:Tls=None",
        "--Email:Smtp:SenderAddress=no-reply@origin.test", "--Email:Smtp:SendingHost=origin.test"
    ];

    private WebApplication Build(string[] arguments, Action<WebApplicationBuilder>? configure = null)
    {
        var builder = WorkerHost.CreateBuilder([.. new WorkerSettings().Arguments(Database.Worker), .. arguments],
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule()]);
        configure?.Invoke(builder);
        return builder.BuildWorker();
    }

    /// <summary>Runs a worker until nothing is left to do. Without a sender, email is off.</summary>
    private async Task RunAsync(TestSender? sender = null, Action<WebApplicationBuilder>? configure = null)
    {
        await using var worker = Build(sender is null ? [] : TestArguments, builder =>
        {
            if (sender is not null)
                Use(builder, sender);
            configure?.Invoke(builder);
        });
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Done);
        await worker.StopAsync(CancellationToken);
    }

    private async Task RevokeAsync(string email) => Assert.False(
        (await _api.ManageAsync<Result>(operators => operators.RevokeAsync(AdminApi.Command(email), CancellationToken))).IsFailure);

    private async Task<string?> ReadAtAsync(Guid id) =>
        (await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray().Single(item => Id(item) == id).Text("readAt");

    /// <summary>A second provider. Nothing else in the module changes for it, which is TF-13-TC09.</summary>
    private sealed class TestSender(Func<EmailMessage, int, EmailOutcome> answer) : IEmailSender
    {
        public const string Name = "test";

        private readonly List<EmailMessage> _sent = [];

        public IReadOnlyList<EmailMessage> Sent
        {
            get
            {
                lock (_sent)
                    return [.. _sent];
            }
        }

        public Task<EmailOutcome> SendAsync(EmailMessage message, CancellationToken cancellationToken)
        {
            int attempt;
            lock (_sent)
            {
                _sent.Add(message);
                attempt = _sent.Count;
            }

            return Task.Run(() => answer(message, attempt), cancellationToken);
        }
    }
}
