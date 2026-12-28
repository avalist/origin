using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.BackgroundJobs;
using Origin.BuildingBlocks.Invitations;
using Origin.Modules.Audit;
using Origin.Modules.Identity;
using Origin.Modules.Notification;
using Origin.Modules.Operations;
using Origin.Modules.Seller;
using Origin.Modules.Seller.Infrastructure;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-008 and TF-07-TC08: from the admin API, through the real worker, to the invitation email.</summary>
public sealed class OwnerInvitationTests(DatabaseFixture database) : OutboxTest(database), IAsyncLifetime
{
    private const string Done = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM seller.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL
            UNION ALL SELECT 1 FROM notification.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)
        """;

    // Mailpit is shared, so each test has its own addresses.
    private readonly string _run = Guid.NewGuid().ToString("N");
    private readonly ConcurrentQueue<string> _apiLogs = new();
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Guid _brand;

    private string Owner => $"owner-{_run}@example.test";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App, configure: builder => builder
            .UseSetting("Logging:LogLevel:Default", "Trace")
            .ConfigureTestServices(services => services.AddSingleton<ILoggerProvider>(new LogCollector(_apiLogs))));
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync($"operator-{_run}@example.test"));
        _brand = await _operator.RegisterBrandAsync("Synthetic roaster");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task AnInvitedOwnerReceivesOneLinkAndTheOperatorSeesItWaiting()
    {
        await ApproveAsync();
        var issuedAt = _api.Clock.GetUtcNow();

        var issued = await InviteAsync($"  {Owner} ");

        var waiting = Assert.Single(await InvitationsAsync());
        Assert.Equal((Owner, "pending", "waiting"), (waiting.Text("email"), waiting.Text("status"), waiting.Text("emailStatus")));
        Assert.Equal(issuedAt.AddDays(7), waiting.GetProperty("expiresAt").GetDateTimeOffset(), TimeSpan.FromSeconds(1));
        Assert.Equal("invited", (await BrandAsync()).Text("ownerState"));

        await RunAsync(SmtpArguments(Database.Smtp.Port));

        Assert.Equal("accepted_by_server", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        var message = Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Owner));
        Assert.Equal("คำเชิญเข้าร่วมแบรนด์ Synthetic roaster", message.Text("Subject"));
        var text = message.Text("Text")!;
        Assert.Contains("เจ้าของของแบรนด์ “Synthetic roaster”", text, StringComparison.Ordinal);
        var token = TokenIn(text);
        Assert.Equal(32, System.Buffers.Text.Base64Url.DecodeFromChars(token).Length);
        Assert.Contains($"href=\"http://localhost:3001/invitation#{token}\"", message.Text("HTML"), StringComparison.Ordinal);
        Assert.Equal(Hash(token), await ScalarAsync("SELECT encode(token_hash, 'hex') FROM seller.invitations"));
        Assert.Equal(
            [$"invitation.issued invitation {issued} brand {_brand}"],
            await QueryAsync("""
                SELECT concat_ws(' ', action, target_type, target_id, scope_type, scope_id)
                FROM audit.records WHERE action LIKE 'invitation.%'
                """));
    }

    [Fact]
    public async Task NothingIsIssuedWhileOnboardingIsNotAllowed()
    {
        await RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", Path(), new { email = Owner });
        await ApproveAsync();
        var id = await InviteAsync();
        await _operator.PauseAsync("brand_onboarding", _brand);

        await RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", $"{Path()}/{id}/resend");

        Assert.Equal("1 1", await ScalarAsync(
            "SELECT concat_ws(' ', (SELECT count(*) FROM seller.outbox_messages), (SELECT count(*) FROM seller.invitation_sends))"));
    }

    [Fact]
    public async Task AnEmailIsNotSentAfterAPauseAndShowsAsFailed()
    {
        await ApproveAsync();
        await InviteAsync();
        await _operator.PauseAsync("brand_onboarding", _brand);

        await RunAsync(SmtpArguments(Database.Smtp.Port));

        Assert.Equal("failed", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        Assert.Equal("activity_unavailable", await ScalarAsync(
            "SELECT error_code FROM notification.outbox_messages WHERE failed_at IS NOT NULL"));
        Assert.Empty(await Mailbox.ReadAsync(Database.Mailpit, Owner));
    }

    [Theory]
    [InlineData(false, "smtp_550")]
    [InlineData(true, "connection")]
    public async Task ARefusedOrUnreachableServerShowsAsFailedAndCanBeResentOrWithdrawn(bool isUnavailable, string error)
    {
        using var server = new FakeSmtpServer(SmtpFault.UnknownUser);
        await ApproveAsync();
        var id = await InviteAsync();

        await RunAsync(SmtpArguments(isUnavailable ? ClosedPort() : server.Port));

        Assert.Equal("failed", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        Assert.Equal(error, await ScalarAsync("SELECT error_code FROM notification.outbox_messages WHERE failed_at IS NOT NULL"));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");
        Assert.Equal("waiting", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/revoke");
        Assert.Equal("revoked", Assert.Single(await InvitationsAsync()).Text("status"));
    }

    [Fact]
    public async Task AWithdrawnInvitationIsShownAsSuchAndSendsNothing()
    {
        await ApproveAsync();
        var id = await InviteAsync();
        await _operator.PauseAsync("brand_onboarding", _brand); // Withdrawing must still work.

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/revoke");

        var withdrawn = Assert.Single(await InvitationsAsync());
        Assert.Equal("revoked", withdrawn.Text("status"));
        Assert.Null(withdrawn.Text("emailStatus"));
        Assert.Equal("none", (await BrandAsync()).Text("ownerState"));
        Assert.Equal("revoked", await ScalarAsync(
            "SELECT status FROM seller.invitations WHERE encrypted_token IS NULL AND ended_at IS NOT NULL"));
        await RunAsync(SmtpArguments(Database.Smtp.Port));
        Assert.Empty(await Mailbox.ReadAsync(Database.Mailpit, Owner));
        await _operator.ReopenAsync("brand_onboarding", version: 2, _brand);
        await RefusedAsync(HttpStatusCode.NotFound, "invitation_unknown", $"{Path()}/{id}/revoke");
        await RefusedAsync(HttpStatusCode.NotFound, "invitation_unknown", $"{Path()}/{id}/resend");
        await InviteAsync();
    }

    [Fact]
    public async Task AResendReplacesTheLinkAndRestartsTheDaysOfAnExpiredInvitation()
    {
        await ApproveAsync();
        var id = await InviteAsync();
        await RunAsync(SmtpArguments(Database.Smtp.Port));
        var first = await ScalarAsync("SELECT encode(token_hash, 'hex') FROM seller.invitations");
        _api.Clock.Advance(TimeSpan.FromDays(8));
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync($"second-{_run}@example.test"));
        Assert.Equal("expired", Assert.Single(await InvitationsAsync()).Text("status"));
        Assert.Equal("expired", (await BrandAsync()).Text("ownerState"));
        await RefusedAsync(HttpStatusCode.Conflict, "invitation_pending", Path(), new { email = $"other-{_run}@example.test" });

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");
        await RunAsync(SmtpArguments(Database.Smtp.Port));

        var resent = Assert.Single(await InvitationsAsync());
        Assert.Equal(("pending", "accepted_by_server"), (resent.Text("status"), resent.Text("emailStatus")));
        Assert.Equal(_api.Clock.GetUtcNow().AddDays(7), resent.GetProperty("expiresAt").GetDateTimeOffset(), TimeSpan.FromSeconds(1));
        var messages = await Mailbox.ReadAsync(Database.Mailpit, Owner);
        Assert.Equal(2, messages.Select(message => TokenIn(message.Text("Text")!)).Distinct().Count());
        var second = await ScalarAsync("SELECT encode(token_hash, 'hex') FROM seller.invitations");
        Assert.NotEqual(first, second);
        Assert.Contains(second, messages.Select(message => Hash(TokenIn(message.Text("Text")!))));
    }

    [Fact]
    public async Task AReplacedIssueIsSkippedAndAnExpiredOneFails()
    {
        await ApproveAsync();
        var id = await InviteAsync();
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");

        await RunAsync(SmtpArguments(Database.Smtp.Port));

        Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Owner));
        Assert.Equal("1", await ScalarAsync("SELECT issue_number::text FROM notification.emails WHERE skipped_at IS NOT NULL"));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");
        await ExecuteAsync("UPDATE seller.invitations SET expires_at = now() - interval '1 minute'");
        await RunAsync(SmtpArguments(Database.Smtp.Port));

        Assert.Equal("failed", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        Assert.Equal("invitation_expired", await ScalarAsync(
            "SELECT error_code FROM notification.outbox_messages WHERE failed_at IS NOT NULL"));
    }

    [Fact]
    public async Task WithoutEmailOrPortalAddressTheStatusSaysSo()
    {
        await ApproveAsync();
        var id = await InviteAsync();

        await RunAsync([]);
        Assert.Equal("off", Assert.Single(await InvitationsAsync()).Text("emailStatus"));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");
        await RunAsync(SmtpArguments(Database.Smtp.Port), brandOrigin: null);

        Assert.Equal("failed", Assert.Single(await InvitationsAsync()).Text("emailStatus"));
        Assert.Equal("brand_origin_missing", await ScalarAsync(
            "SELECT error_code FROM notification.outbox_messages WHERE failed_at IS NOT NULL"));
    }

    [Fact]
    public async Task ABrandWithAnOwnerNeedsAReasonForAnother()
    {
        await ApproveAsync();
        await ExecuteAsync($"""
            INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
            VALUES (gen_random_uuid(), '{_brand}', gen_random_uuid(), 'owner', now(), 1)
            """);

        await RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", Path(), new { email = Owner });
        await _operator.ExpectAsync(HttpStatusCode.Created, Path(), new { email = Owner, reason = "Synthetic ownership change" });

        Assert.Equal("active", (await BrandAsync()).Text("ownerState"));
        Assert.Equal("Synthetic ownership change", await ScalarAsync(
            "SELECT reason FROM audit.records WHERE action = 'invitation.issued'"));
    }

    [Fact]
    public async Task WrongInputsAndOtherBrandsAreRefused()
    {
        await ApproveAsync();
        foreach (var body in (object[])
                 [
                     new { email = "" }, new { email = "not-an-address" }, new { email = "Name <a@example.test>" },
                     new { email = Owner, reason = "short" }
                 ])
        {
            await RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", Path(), body);
        }

        var id = await InviteAsync();
        var other = await _operator.RegisterBrandAsync("Other brand");
        await _operator.ApproveAsync("brand_onboarding", brandId: other);
        var unknown = Guid.CreateVersion7();
        foreach (var change in (string[])["resend", "revoke"])
        {
            await RefusedAsync(HttpStatusCode.NotFound, "invitation_unknown", $"brands/{other}/owner-invitations/{id}/{change}");
            await RefusedAsync(HttpStatusCode.NotFound, "brand_unknown", $"brands/{unknown}/owner-invitations/{id}/{change}");
        }

        await RefusedAsync(HttpStatusCode.NotFound, "brand_unknown", $"brands/{unknown}/owner-invitations", new { email = Owner });
    }

    [Fact]
    public async Task PeopleWithoutAnOperatorSessionCannotInviteOrRead()
    {
        await ApproveAsync();
        var id = await InviteAsync();
        var brandUser = await _api.SignedInAsync(await _api.EnrolledAsync($"brand-{_run}@example.test", Area.Brand));
        var cookies = brandUser.Token!;

        Assert.Equal(HttpStatusCode.Unauthorized, await _api.StatusWithTokenAsync(
            cookies, $"brands/{_brand}", Area.Admin, cookie: Area.Brand));
        Assert.Equal(HttpStatusCode.Unauthorized, await _api.StatusWithTokenAsync(cookies, $"brands/{_brand}"));
        var anonymous = _api.Browser();
        foreach (var path in (string[])[Path(), $"{Path()}/{id}/resend", $"{Path()}/{id}/revoke"])
        {
            using var response = await anonymous.PostAsync(path, new { email = Owner });
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task NoTokenOrAddressReachesLogsTelemetryEventsAuditOrErrors()
    {
        using var sink = new OtlpSink();
        using var server = new FakeSmtpServer(SmtpFault.UnknownUser);
        await ApproveAsync();
        await InviteAsync();
        string[] telemetry = [$"--OTEL_EXPORTER_OTLP_ENDPOINT={sink.Endpoint}", "--OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf", "--Logging:LogLevel:Default=Trace"];

        // One email is refused by a server that repeats the address, and one is accepted.
        await RunAsync([.. SmtpArguments(server.Port), .. telemetry], sink: true);
        var id = Assert.Single(await InvitationsAsync()).GetProperty("id").GetGuid();
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Path()}/{id}/resend");
        await RunAsync([.. SmtpArguments(Database.Smtp.Port), .. telemetry], sink: true);

        var token = TokenIn(Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Owner)).Text("Text")!);
        var encrypted = await ScalarAsync("SELECT encrypted_token FROM seller.invitations");
        Assert.DoesNotContain(token, encrypted, StringComparison.Ordinal);
        var stored = string.Join('\n', await QueryAsync("""
            SELECT to_jsonb(row)::text FROM seller.outbox_messages row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.outbox_messages row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.emails row
            UNION ALL SELECT to_jsonb(row)::text FROM notification.email_attempts row
            UNION ALL SELECT to_jsonb(row)::text FROM audit.records row
            UNION ALL SELECT to_jsonb(row)::text FROM seller.invitation_sends row
            """));
        Assert.Contains("seller.invitation_issued.v1", sink.Received("traces"), StringComparison.Ordinal);
        Assert.NotEmpty(_apiLogs);
        foreach (var text in (string[])[sink.Received("traces"), sink.Received("logs"), sink.Received("metrics"), stored, string.Join('\n', _apiLogs)])
        {
            Assert.DoesNotContain(Owner, text, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(token, text, StringComparison.Ordinal);
            Assert.DoesNotContain(encrypted, text, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void OutsideDevelopmentTheBrandPortalNeedsHttps()
    {
        static BrandPortal Portal(string? origin, string environment) => new(
            new ConfigurationBuilder().AddInMemoryCollection([new("Brand:Origin", origin)]).Build(),
            new HostingEnvironment { EnvironmentName = environment });

        Assert.Throws<InvalidOperationException>(() => Portal("http://brands.example.test", Environments.Production));
        Assert.Equal("https://brands.example.test/invitation#t", Portal("https://brands.example.test/", Environments.Production).InvitationLink("t"));
        Assert.Null(Portal(null, Environments.Production).InvitationLink("t"));
    }

    private string Path() => $"brands/{_brand}/owner-invitations";

    private Task ApproveAsync() => _operator.ApproveAsync("brand_onboarding", brandId: _brand);

    private async Task<Guid> InviteAsync(string? email = null) =>
        (await _operator.ExpectAsync(HttpStatusCode.Created, Path(), new { email = email ?? Owner })).GetProperty("id").GetGuid();

    private Task RefusedAsync(HttpStatusCode status, string code, string path, object? body = null) =>
        _operator.RefusedAsync(status, code, path, body);

    private Task<JsonElement> BrandAsync() => _operator.GetAsync($"brands/{_brand}");

    private async Task<IReadOnlyList<JsonElement>> InvitationsAsync() =>
        [.. (await BrandAsync()).GetProperty("ownerInvitations").EnumerateArray()];

    private static string TokenIn(string text) =>
        text.Split("http://localhost:3001/invitation#")[1].ReplaceLineEndings("\n").Split('\n')[0];

    private static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

    private static int ClosedPort()
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        return ((IPEndPoint)listener.LocalEndpoint).Port;
    }

    private static string[] SmtpArguments(int port) =>
    [
        "--Email:Provider=smtp", "--Email:Smtp:Host=127.0.0.1", $"--Email:Smtp:Port={port}", "--Email:Smtp:Tls=None",
        "--Email:Smtp:SenderAddress=no-reply@origin.test", "--Email:Smtp:SendingHost=origin.test"
    ];

    /// <summary>Runs a worker until nothing is left to do.</summary>
    private async Task RunAsync(string[] arguments, string? brandOrigin = AdminApi.BrandOrigin, bool sink = false)
    {
        var builder = WorkerHost.CreateBuilder(
            [.. new WorkerSettings().Arguments(Database.Worker), .. arguments, $"--Brand:Origin={brandOrigin}"],
            [new IdentityModule(), new AuditModule(), new OperationsModule(), new NotificationModule(), new SellerModule()]);
        await using var worker = builder.BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Done);
        await worker.StopAsync(CancellationToken);
        if (sink)
        {
            Assert.True(worker.Services.GetRequiredService<TracerProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<MeterProvider>().ForceFlush());
            Assert.True(worker.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        }
    }

    private sealed class HostingEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = "";
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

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
