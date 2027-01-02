using System.Collections.Concurrent;
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BackgroundJobs;
using Origin.Modules.Audit;
using Origin.Modules.Campaigns;
using Origin.Modules.Catalogue;
using Origin.Modules.Content;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Reporting;
using Origin.Modules.Seller;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>US-001 to US-003 by email code: from the consumer API, through the real worker, to the email and back.</summary>
public sealed partial class ConsumerSignInTests(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    /// <summary>Nothing is left to do now. The deletion of codes waits for a day.</summary>
    private const string Sent = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM identity.outbox_messages
                WHERE processed_at IS NULL AND failed_at IS NULL AND next_attempt_at <= clock_timestamp()
            UNION ALL SELECT 1 FROM notification.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)
        """;

    // Mailpit is shared, so each test has its own addresses.
    private readonly string _run = Guid.NewGuid().ToString("N");
    private readonly ConcurrentQueue<string> _apiLogs = new();
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    private string Email => $"consumer-{_run}@example.test";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App, configure: builder => builder
            .UseSetting("Logging:LogLevel:Default", "Trace")
            .ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(new LogCollector(_apiLogs))));
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync($"operator-{_run}@example.test"));
        await _operator.ApproveAsync("consumer_accounts");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task ACodeOpensAnAccountOnceAndLaterSignsInToTheSameOne()
    {
        var first = _api.Visitor();
        await first.RequestCodeAsync($" {Email.ToUpperInvariant()} ");
        Assert.Equal(Email, (await first.GetAsync("sign-in")).GetProperty("code").Text("sentTo"));
        var firstCode = await ReadCodeAsync(Email);
        var second = _api.Visitor();
        await second.RequestCodeAsync(Email);
        var secondCode = await ReadCodeAsync(Email, firstCode);
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));

        // Both open the address at the same moment.
        var answers = await Task.WhenAll(VerifyAsync(first, firstCode), VerifyAsync(second, secondCode));

        Assert.Single(answers, answer => answer.GetProperty("opened").GetBoolean());
        var session = await first.GetAsync("session");
        Assert.Equal(Email, session.Text("email"));
        Assert.True(session.GetProperty("isFresh").GetBoolean());
        Assert.Equal(JsonValueKind.Null, (await first.GetAsync("sign-in")).GetProperty("code").ValueKind);

        var later = _api.Visitor();
        await later.RequestCodeAsync(Email);
        var laterCode = await ReadCodeAsync(Email, firstCode, secondCode);
        Assert.False((await VerifyAsync(later, laterCode)).GetProperty("opened").GetBoolean());
        Assert.Equal("1 3", await ScalarAsync(
            "SELECT concat_ws(' ', count(DISTINCT consumer_id), count(*)) FROM identity.consumer_sessions"));
    }

    [Fact]
    public async Task ACodeWorksOnceInTheBrowserThatAskedAndForFiveTries()
    {
        var browser = _api.Visitor();
        await browser.RequestCodeAsync(Email);
        var replaced = await ReadCodeAsync(Email);
        await browser.RequestCodeAsync(Email);
        var code = await ReadCodeAsync(Email, replaced);
        await RefusedAsync(browser, replaced);
        await RefusedAsync(_api.Visitor(), code);

        // The same code twice at the same moment signs in once.
        var cookie = browser.Cookie(ConsumerBrowser.CodeCookie)!;
        var copy = _api.Visitor();
        copy.Receive(ConsumerBrowser.CodeCookie, cookie);
        var answers = await Task.WhenAll(((ConsumerBrowser[])[browser, copy]).Select(async each =>
        {
            using var response = await each.PostAsync("sign-in/verify", new { code });
            return response.StatusCode;
        }));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.BadRequest], answers.Order());

        var guessing = _api.Visitor();
        await guessing.RequestCodeAsync(Email);
        var right = await ReadCodeAsync(Email, replaced, code);
        foreach (var _ in Enumerable.Range(0, 5))
            await RefusedAsync(guessing, Wrong(right));
        await RefusedAsync(guessing, right);
    }

    [Fact]
    public async Task AnAddressGetsFiveCodesAnHourAndTenADay()
    {
        // One browser that keeps its cookie, and others at the same moment.
        var browser = _api.Visitor();
        await browser.RequestCodeAsync(Email);
        await browser.RequestCodeAsync(Email);
        Assert.Equal(3, await CountAcceptedAsync(6));
        await LimitedAsync(browser);
        await browser.RequestCodeAsync($"other-{_run}@example.test");

        _api.Clock.Advance(TimeSpan.FromMinutes(61));
        Assert.Equal(5, await CountAcceptedAsync(5));
        _api.Clock.Advance(TimeSpan.FromMinutes(61));
        await LimitedAsync(browser);
        _api.Clock.Advance(TimeSpan.FromHours(23));
        await browser.RequestCodeAsync(Email);
    }

    [Fact]
    public async Task WhileAccountsArePausedOnlyAnAddressWithAnAccountGetsACode()
    {
        await SignedInAsync(Email);
        var unknown = $"unknown-{_run}@example.test";
        var early = _api.Visitor();
        await early.RequestCodeAsync(unknown);
        var earlyCode = await ReadCodeAsync(unknown);
        await _operator.PauseAsync("consumer_accounts");

        // A code from before the pause proves the address, but opens nothing.
        await early.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "sign-in/verify", new { code = earlyCode });
        var known = _api.Visitor();
        var other = _api.Visitor();
        Assert.Equal(await AnswerAsync(known, Email), await AnswerAsync(other, unknown));
        Assert.False((await other.GetAsync("sign-in")).GetProperty("canOpenAccount").GetBoolean());

        await RunWorkerAsync();

        Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, unknown));
        var codes = await CodesAsync(Email);
        Assert.Equal(2, codes.Count);
        await VerifyAsync(known, codes[0]);
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task SigningOutEndsCopiedSessionsAndOptionallyEveryOtherOneOfTheAccount()
    {
        var phone = await SignedInAsync(Email);
        var laptop = await SignedInAsync(Email);
        var stranger = await SignedInAsync($"stranger-{_run}@example.test");
        var copy = _api.Visitor();
        copy.Receive(ConsumerBrowser.SessionCookie, phone.Cookie(ConsumerBrowser.SessionCookie)!);
        Assert.True(await copy.IsSignedInAsync());

        await phone.ExpectAsync(HttpStatusCode.NoContent, "sign-out");

        Assert.Null(phone.Cookie(ConsumerBrowser.SessionCookie));
        Assert.False(await copy.IsSignedInAsync());
        Assert.True(await laptop.IsSignedInAsync());

        phone = await SignedInAsync(Email);
        await phone.ExpectAsync(HttpStatusCode.NoContent, "sign-out-everywhere");

        Assert.False(await laptop.IsSignedInAsync());
        Assert.True(await stranger.IsSignedInAsync());
    }

    [Fact]
    public async Task ConsumerAndPortalSessionsNeverCountForEachOther()
    {
        var consumer = (await SignedInAsync(Email)).Cookie(ConsumerBrowser.SessionCookie)!;
        var owner = await _api.SignedInAsync(await _api.EnrolledAsync(Email, Area.Brand));

        foreach (var area in (Area[])[Area.Admin, Area.Brand])
            Assert.Equal(HttpStatusCode.Unauthorized, await _api.StatusWithTokenAsync(consumer, area: area));
        foreach (var token in (string[])[owner.Token!, _operator.Token!])
        {
            var visitor = _api.Visitor();
            // Under the portals' names, as they arrive on one host, and renamed.
            visitor.Receive(AdminApi.SessionCookieOf(Area.Admin), token);
            visitor.Receive(AdminApi.SessionCookieOf(Area.Brand), token);
            Assert.False(await visitor.IsSignedInAsync());
            visitor.Receive(ConsumerBrowser.SessionCookie, token);
            Assert.False(await visitor.IsSignedInAsync());
        }
    }

    [Fact]
    public async Task ACodeIsDeletedAfterADay()
    {
        await _api.Visitor().RequestCodeAsync(Email);
        Assert.Equal("1", await ScalarAsync("""
            SELECT count(*)::text FROM identity.outbox_messages item JOIN identity.consumer_codes code ON code.id = item.aggregate_id
            WHERE item.type = 'identity.consumer_mail_due.v1' AND item.next_attempt_at = code.created_at + interval '24 hours'
            """));
        await RunWorkerAsync();
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM identity.consumer_codes"));

        await ExecuteAsync("UPDATE identity.outbox_messages SET next_attempt_at = now() WHERE processed_at IS NULL");
        await RunWorkerAsync();

        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM identity.consumer_codes"));
    }

    [Fact]
    public async Task TheCookiesAreHiddenFromScriptsAndNothingElseHoldsASecret()
    {
        using var sink = new OtlpSink();
        var browser = _api.Visitor();
        using var requested = await browser.PostAsync("sign-in/code", new { email = Email });
        AssertProtected(Assert.Single(requested.Headers.GetValues("Set-Cookie")), ConsumerBrowser.CodeCookie, 600);
        var browserToken = browser.Cookie(ConsumerBrowser.CodeCookie)!;
        await RunWorkerAsync(
            $"--OTEL_EXPORTER_OTLP_ENDPOINT={sink.Endpoint}", "--OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf",
            "--Logging:LogLevel:Default=Trace");
        var code = Assert.Single(await CodesAsync(Email));
        var message = Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Email));
        Assert.DoesNotContain(code, message.Text("Subject")!, StringComparison.Ordinal);
        using var verified = await browser.PostAsync("sign-in/verify", new { code });
        AssertProtected(verified.Headers.GetValues("Set-Cookie").First(), ConsumerBrowser.SessionCookie, 90 * 24 * 60 * 60);
        var session = browser.Cookie(ConsumerBrowser.SessionCookie)!;

        var stored = string.Join('\n', await QueryAsync("""
            SELECT to_jsonb(row)::text FROM identity.outbox_messages row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.outbox_messages row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.emails row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.email_attempts row
            UNION ALL SELECT to_jsonb(row)::text FROM audit.records row
            """));
        var kept = string.Join('\n', await QueryAsync("""
            SELECT concat_ws(' ', protected_code, encode(browser_hash, 'hex')) FROM identity.consumer_codes
            UNION ALL SELECT encode(token_hash, 'hex') FROM identity.consumer_sessions
            """));
        Assert.Contains("identity.consumer_mail_requested.v1", sink.Received("traces"), StringComparison.Ordinal);
        Assert.NotEmpty(_apiLogs);
        foreach (var text in (string[])[sink.Received("traces"), sink.Received("logs"), sink.Received("metrics"), stored, string.Join('\n', _apiLogs)])
        {
            Assert.DoesNotContain(Email, text, StringComparison.OrdinalIgnoreCase);
            // Six digits can be part of a longer number, such as a time.
            Assert.DoesNotMatch($"(?<![0-9a-fA-F.-]){code}(?![0-9a-fA-F.-])", text);
        }

        foreach (var text in (string[])[sink.Received("traces"), sink.Received("logs"), stored, kept, string.Join('\n', _apiLogs)])
        {
            Assert.DoesNotContain(browserToken, text, StringComparison.Ordinal);
            Assert.DoesNotContain(session, text, StringComparison.Ordinal);
        }
    }

    private static void AssertProtected(string cookie, string name, int seconds)
    {
        Assert.StartsWith(name + "=", cookie, StringComparison.Ordinal);
        foreach (var attribute in (string[])["; path=/", "; secure", "; samesite=lax", "; httponly", $"; max-age={seconds}"])
            Assert.Contains(attribute, cookie, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("domain=", cookie, StringComparison.OrdinalIgnoreCase);
    }

    private async Task<ConsumerBrowser> SignedInAsync(string email)
    {
        var used = await CodesAsync(email);
        var browser = _api.Visitor();
        await browser.RequestCodeAsync(email);
        await VerifyAsync(browser, await ReadCodeAsync(email, [.. used]));
        return browser;
    }

    private static Task<JsonElement> VerifyAsync(ConsumerBrowser browser, string code) =>
        browser.ExpectAsync(HttpStatusCode.OK, "sign-in/verify", new { code });

    private static Task RefusedAsync(ConsumerBrowser browser, string code) =>
        browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "sign-in/verify", new { code });

    private Task LimitedAsync(ConsumerBrowser browser) =>
        browser.RefusedAsync(HttpStatusCode.TooManyRequests, "code_limit", "sign-in/code", new { email = Email });

    private async Task<int> CountAcceptedAsync(int requests) =>
        (await Task.WhenAll(Enumerable.Range(0, requests).Select(async _ =>
        {
            using var response = await _api.Visitor().PostAsync("sign-in/code", new { email = Email });
            return response.StatusCode;
        }))).Count(status => status == HttpStatusCode.Accepted);

    /// <summary>Everything that a visitor can see of the answer, except the token in the cookie.</summary>
    private static async Task<string> AnswerAsync(ConsumerBrowser browser, string email)
    {
        using var response = await browser.PostAsync("sign-in/code", new { email });
        var body = await response.Content.ReadAsStringAsync(CancellationToken);
        var cookies = response.Headers.GetValues("Set-Cookie").Select(cookie => Token().Replace(cookie, "="));
        return $"{(int)response.StatusCode} {body} {string.Join(',', cookies)}";
    }

    private static string Wrong(string code) => code == "000000" ? "000001" : "000000";

    /// <summary>Lets the worker send what is waiting, and reads the one code that is not among the others.</summary>
    private async Task<string> ReadCodeAsync(string email, params string[] others)
    {
        await RunWorkerAsync();
        return Assert.Single((await CodesAsync(email)).Except(others));
    }

    /// <summary>The codes in the mailbox of this address, the newest first.</summary>
    private async Task<IReadOnlyList<string>> CodesAsync(string email) =>
        [.. (await Mailbox.ReadAsync(Database.Mailpit, email)).Select(message => Code().Match(message.Text("Text")!).Value)];

    /// <summary>Runs a worker until nothing is left to do now.</summary>
    private async Task RunWorkerAsync(params string[] arguments)
    {
        var builder = WorkerHost.CreateBuilder(
            [.. new WorkerSettings().Arguments(Database.Worker), "--Email:Provider=smtp", "--Email:Smtp:Host=127.0.0.1",
                $"--Email:Smtp:Port={Database.Smtp.Port}", "--Email:Smtp:Tls=None",
                "--Email:Smtp:SenderAddress=no-reply@origin.test", "--Email:Smtp:SendingHost=origin.test", .. arguments],
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule(),
                new CatalogueModule(), new ContentModule(), new ReportingModule(), new CampaignsModule()]);
        await using var worker = builder.BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Sent);
        await worker.StopAsync(CancellationToken);
        if (arguments.Length > 0)
        {
            Assert.True(worker.Services.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        }
    }

    [GeneratedRegex(@"^\d{6}(?=\r?$)", RegexOptions.Multiline)]
    private static partial Regex Code();

    [GeneratedRegex("=[0-9a-f]{64}")]
    private static partial Regex Token();

    private sealed class LogCollector(ConcurrentQueue<string> entries) : ILoggerProvider, ILogger
    {
        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            entries.Enqueue($"{formatter(state, exception)} {exception}");

        public void Dispose()
        {
        }
    }
}
