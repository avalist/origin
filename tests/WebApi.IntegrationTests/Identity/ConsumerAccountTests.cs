using System.Net;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.DependencyInjection;
using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Content;
using Origin.WebApi.IntegrationTests.Notification;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using Origin.WebApi.IntegrationTests.Telemetry;

namespace Origin.WebApi.IntegrationTests.Identity;

/// <summary>
/// US-003 for the email, US-073, and what a signed-in consumer leaves behind: from the API, through the real worker, to
/// the email and the other modules.
/// </summary>
public sealed class ConsumerAccountTests(DatabaseFixture server) : ConsumerTest(server), IDisposable
{
    private const string Subject = "subject-that-nobody-may-read";

    private readonly DatabaseFixture _server = server;
    private readonly FakeProviders _providers = new();
    private readonly OtlpSink _sink = new();

    private string NewEmail => $"new-{Run}@example.test";

    public void Dispose()
    {
        _providers.Dispose();
        _sink.Dispose();
    }

    private protected override void Configure(IWebHostBuilder builder)
    {
        _providers.SetUp(builder, "google");
        foreach (var (key, value) in _server.FileSettings)
            builder.UseSetting(key, value);
        builder.UseSetting("OTEL_EXPORTER_OTLP_ENDPOINT", _sink.Endpoint)
            .UseSetting("OTEL_EXPORTER_OTLP_PROTOCOL", "http/protobuf");
    }

    [Fact]
    public async Task AConfirmedAddressReplacesTheEmailAndTheEarlierOneIsTold()
    {
        var browser = await SignedInAsync(Email);
        var laptop = await SignedInAsync(Email);
        await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail.ToUpperInvariant() });
        var waiting = (await browser.GetAsync("sign-in")).GetProperty("code");
        Assert.Equal((NewEmail, "change_email"), (waiting.Text("sentTo"), waiting.Text("purpose")));
        var code = await ReadCodeAsync(NewEmail);

        // It neither signs in, nor works for another account that got hold of the cookie.
        await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "sign-in/verify", new { code });
        var other = await SignedInAsync($"other-{Run}@example.test");
        other.Receive(ConsumerBrowser.CodeCookie, browser.Cookie(ConsumerBrowser.CodeCookie)!);
        await other.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "email/verify", new { code });
        await browser.ExpectAsync(HttpStatusCode.NoContent, "email/verify", new { code });

        Assert.Null(browser.Cookie(ConsumerBrowser.CodeCookie));
        Assert.Equal(NewEmail, (await laptop.GetAsync("session")).Text("email"));
        await RunWorkerAsync();
        var told = (await Mailbox.ReadAsync(Database.Mailpit, Email))[0];
        Assert.Contains("ถูกเปลี่ยนแล้ว", told.Text("Subject"), StringComparison.Ordinal);
        Assert.DoesNotContain(NewEmail, told.ToString(), StringComparison.OrdinalIgnoreCase);
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM identity.consumer_notices"));

        // The new address signs in to the account, and the earlier one is free again.
        await SignedInAsync(NewEmail);
        Assert.Equal("2", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
        await SignedInAsync(Email);
        Assert.Equal("3", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task OnlyTheRightCodeRevealsThatAnAddressIsTaken()
    {
        var taken = $"taken-{Run}@example.test";
        await SignedInAsync(taken);
        var used = await CodesAsync(taken);
        var browser = await SignedInAsync(Email);
        var rival = await SignedInAsync($"rival-{Run}@example.test");

        var free = await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        Assert.Equal(free, await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = taken }));
        var code = await ReadCodeAsync(taken, [.. used]);
        await browser.RefusedAsync(HttpStatusCode.BadRequest, "code_invalid", "email/verify",
            new { code = code == "000000" ? "000001" : "000000" });
        await browser.RefusedAsync(HttpStatusCode.Conflict, "email_taken", "email/verify", new { code });
        Assert.Equal(Email, (await browser.GetAsync("session")).Text("email"));

        // Two accounts confirm the same free address at the same moment.
        var earlier = await CodesAsync(NewEmail);
        await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        var first = await ReadCodeAsync(NewEmail, [.. earlier]);
        await rival.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        var second = await ReadCodeAsync(NewEmail, [.. earlier, first]);
        var answers = await Task.WhenAll(new[] { (browser, first), (rival, second) }.Select(async each =>
        {
            using var response = await each.Item1.PostAsync("email/verify", new { code = each.Item2 });
            return response.StatusCode;
        }));
        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Order());
    }

    [Fact]
    public async Task ChangingTheEmailAndDeletingNeedAFreshSignInAndOnlyDeletingWorksWhilePaused()
    {
        var browser = await SignedInAsync(Email);
        await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        var code = await ReadCodeAsync(NewEmail);
        Api.Clock.Advance(TimeSpan.FromMinutes(16));

        await browser.RefusedAsync(HttpStatusCode.Forbidden, "sign_in_not_fresh", "email/code", new { email = NewEmail });
        await browser.RefusedAsync(HttpStatusCode.Forbidden, "sign_in_not_fresh", "email/verify", new { code });
        Assert.Equal("sign_in_not_fresh", await browser.DeleteAccountAsync());

        var fresh = await SignedInAsync(Email);
        await fresh.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        code = await ReadCodeAsync(NewEmail, code);
        await Operator.PauseAsync("consumer_accounts");
        await fresh.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "email/code", new { email = NewEmail });
        await fresh.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "email/verify", new { code });
        Assert.Equal(Email, (await fresh.GetAsync("session")).Text("email"));
        Assert.Null(await fresh.DeleteAccountAsync());
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM identity.consumers"));
    }

    [Fact]
    public async Task ADeletedAccountLeavesOnlyTotals()
    {
        var (_, _, product, channel) = await SellAsync();
        var visit = $"{product}/channels/{channel}/visit";
        var laptop = await SignedInAsync(Email);
        var browser = await SignedInAsync(Email);
        var person = new Person(Subject);
        Assert.Equal("/sign-in/finish", await _providers.ReturnAsync(browser, "google", person));
        await browser.ExpectAsync(HttpStatusCode.NoContent, "providers");
        var other = await SignedInAsync($"other-{Run}@example.test");
        foreach (var visitor in (ConsumerBrowser[])[browser, other])
            Assert.Equal(HttpStatusCode.Redirect, await visitor.VisitAsync(visit));
        await UntilAsync("SELECT 'saved' FROM reporting.daily_counts HAVING sum(count) = 2");
        var id = await ScalarAsync($"SELECT id::text FROM identity.consumers WHERE email = '{Email}'");
        // Codes that wait, for this address and for the one that the account wanted.
        var stranger = Api.Visitor();
        await stranger.RequestCodeAsync(Email);
        await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });
        Assert.Contains("reporting.pairs", await TablesWithAsync(id));

        Assert.Null(await browser.DeleteAccountAsync());

        foreach (var cookie in (string[])[ConsumerBrowser.SessionCookie, ConsumerBrowser.CodeCookie, ConsumerBrowser.ProviderCookie])
            Assert.Null(browser.Cookie(cookie));
        Assert.False(await laptop.IsSignedInAsync());
        Assert.Equal(["identity.consumer_notices"], await TablesWithAsync(Email));
        Assert.Empty(await TablesWithAsync(NewEmail));
        Assert.Empty(await TablesWithAsync(Subject));
        Assert.Equal("00:00:10", await ScalarAsync("""
            SELECT (next_attempt_at - occurred_at)::text FROM identity.outbox_messages WHERE type = 'identity.consumer_deleted.v1'
            """));

        await ExecuteAsync("UPDATE identity.outbox_messages SET next_attempt_at = now() WHERE type = 'identity.consumer_deleted.v1'");
        await RunWorkerAsync(
            $"--OTEL_EXPORTER_OTLP_ENDPOINT={_sink.Endpoint}", "--OTEL_EXPORTER_OTLP_PROTOCOL=http/protobuf",
            "--Logging:LogLevel:Default=Trace");

        Assert.Empty(await TablesWithAsync(Email));
        Assert.Equal(["identity.outbox_messages"], await TablesWithAsync(id));
        Assert.Equal("1 2", await ScalarAsync("""
            SELECT concat_ws(' ', (SELECT count(*) FROM reporting.pairs), (SELECT sum(count) FROM reporting.daily_counts))
            """));
        Assert.Equal($"other-{Run}@example.test", (await other.GetAsync("session")).Text("email"));
        var message = Assert.Single(await Mailbox.ReadAsync(Database.Mailpit, Email),
            message => message.Text("Subject")!.Contains("ลบบัญชี", StringComparison.Ordinal));
        Assert.DoesNotContain(id, message.ToString(), StringComparison.Ordinal);

        Assert.True(Api.Services.GetRequiredService<TracerProvider>().ForceFlush());
        Assert.True(Api.Services.GetRequiredService<MeterProvider>().ForceFlush());
        Assert.True(Api.Services.GetRequiredService<LoggerProvider>().ForceFlush());
        Assert.Contains("deleted", _sink.Received("metrics"), StringComparison.Ordinal);
        foreach (var secret in (string[])[Email, NewEmail, Subject, id])
        {
            foreach (var text in (string[])[_sink.Received("traces"), _sink.Received("logs"), _sink.Received("metrics"), string.Join('\n', ApiLogs)])
                Assert.DoesNotContain(secret, text, StringComparison.OrdinalIgnoreCase);
        }

        // The same address and provider account start again, with nothing of the earlier account.
        var again = await SignedInAsync(Email);
        Assert.Empty((await again.GetAsync("session")).GetProperty("providers").EnumerateArray());
        Assert.Equal("/sign-in/finish", await _providers.ReturnAsync(again, "google", person));
        await again.ExpectAsync(HttpStatusCode.NoContent, "providers");
        Assert.NotEqual(id, await ScalarAsync($"SELECT id::text FROM identity.consumers WHERE email = '{Email}'"));
    }

    [Fact]
    public async Task DeletingAnAccountDoesNotResetTheLimitOfAnAddress()
    {
        var browser = await SignedInAsync(Email);
        foreach (var _ in Enumerable.Range(0, 5))
            await browser.ExpectAsync(HttpStatusCode.Accepted, "email/code", new { email = NewEmail });

        Assert.Null(await browser.DeleteAccountAsync());

        Assert.Empty(await TablesWithAsync(NewEmail));
        await Api.Visitor().RefusedAsync(HttpStatusCode.TooManyRequests, "code_limit", "sign-in/code", new { email = NewEmail });
        Api.Clock.Advance(TimeSpan.FromMinutes(61));
        await Api.Visitor().RequestCodeAsync(NewEmail);
    }

    [Fact]
    public async Task ALastMessageThatCannotBeSentLosesItsAddressAfterADayAndWithoutAnEmailThereIsNone()
    {
        var nameless = Api.Visitor();
        await _providers.ReturnAsync(nameless, "google", new Person(Subject));
        await nameless.ExpectAsync(HttpStatusCode.Created, "accounts");
        Assert.Null(await nameless.DeleteAccountAsync());
        Assert.Equal("0", await ScalarAsync(
            "SELECT count(*)::text FROM identity.outbox_messages WHERE type LIKE 'identity.consumer_mail%'"));

        Assert.Null(await (await SignedInAsync(Email)).DeleteAccountAsync());
        Assert.Equal("1", await ScalarAsync("""
            SELECT count(*)::text FROM identity.outbox_messages item JOIN identity.consumer_notices notice ON notice.id = item.aggregate_id
            WHERE item.type = 'identity.consumer_mail_due.v1' AND item.next_attempt_at = notice.created_at + interval '24 hours'
            """));
        // The email waits, as while the mail server is down, and the day is over.
        await ExecuteAsync("""
            UPDATE identity.outbox_messages SET next_attempt_at = CASE type
                WHEN 'identity.consumer_mail_due.v1' THEN now() ELSE now() + interval '1 day' END
            WHERE processed_at IS NULL
            """);
        await RunWorkerAsync();

        Assert.Empty(await TablesWithAsync(Email));
    }

    [Fact]
    public async Task AVisitOfASignedInConsumerCountsAsOneAndKeepsTheSessionAlive()
    {
        var (owner, shop, product, channel) = await SellAsync();
        var contact = new JsonObject
        {
            ["id"] = Guid.CreateVersion7(), ["type"] = "contact", ["schemaVersion"] = 1, ["channelIds"] = new JsonArray(channel)
        };
        await StorefrontTests.SaveAsync(owner, 0, StorefrontTests.Content("forest", contact));
        await StorefrontPublicationTests.RequestAsync(owner, 1);
        await using (var worker = BuildWorker())
        {
            await worker.StartAsync(CancellationToken);
            await UntilAsync("SELECT 'done' FROM content.publications WHERE status = 'acknowledged'");
            await worker.StopAsync(CancellationToken);
        }

        var consumer = await SignedInAsync(Email);
        Api.Clock.Advance(TimeSpan.FromDays(20));
        foreach (var visitor in (ConsumerBrowser[])[consumer, Api.Visitor()])
        {
            foreach (var page in (string[])[shop, product])
            {
                Assert.Equal(HttpStatusCode.OK, await visitor.VisitAsync(page));
                Assert.Equal(HttpStatusCode.Redirect, await visitor.VisitAsync($"{page}/channels/{channel}/visit"));
            }
        }

        await UntilAsync("SELECT 'saved' FROM reporting.daily_counts HAVING sum(count) = 8");
        Assert.Equal(
            [
                "product outbound_click consumer 1", "product outbound_click guest 1", "product view consumer 1", "product view guest 1",
                "shop outbound_click consumer 1", "shop outbound_click guest 1", "shop view consumer 1", "shop view guest 1"
            ],
            (await QueryAsync($"""
                SELECT concat_ws(' ', CASE product_id WHEN '{Guid.Empty}' THEN 'shop' ELSE 'product' END, type,
                    CASE WHEN signed_in THEN 'consumer' ELSE 'guest' END, count) FROM reporting.daily_counts
                """)).Order(StringComparer.Ordinal));
        Assert.Equal("1", await ScalarAsync(
            "SELECT count(*)::text FROM reporting.pairs JOIN identity.consumers ON consumers.id = pairs.account_id"));
        Api.Clock.Advance(TimeSpan.FromDays(20));
        Assert.True(await consumer.IsSignedInAsync());
        // The account page reads the session, and counts as use too.
        Api.Clock.Advance(TimeSpan.FromDays(20));
        Assert.True(await consumer.IsSignedInAsync());
    }

    /// <summary>A brand with one public product and a channel. Gives the public paths of the shop and the product.</summary>
    private async Task<(AdminBrowser Owner, string Shop, string Product, Guid Channel)> SellAsync()
    {
        await Operator.ApproveAsync("visitor_events");
        await Operator.ApproveAsync("public_publishing");
        var (brand, _, owner) = await Api.ApprovedSellerAsync(Database, Operator, $"owner-{Run}@example.test");
        var (product, _) = await owner.PassedProductAsync(Operator, brand);
        var channel = await owner.AddChannelAsync();
        var shop = $"shops/shop-{brand:N}";
        return (owner, shop, $"{shop}/{product.Path}", channel);
    }
}
