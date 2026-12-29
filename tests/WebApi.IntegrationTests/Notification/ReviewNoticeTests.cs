using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>
/// The notices of US-011-AC01, AC02 and US-014-AC01, and TF-08-TC04 for events: from the API, through the real worker,
/// to operators and to the owner.
/// </summary>
public sealed class ReviewNoticeTests(DatabaseFixture server) : OutboxTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the owner";
    private const string Address = "https://shop.example.com/";
    private const string BrandResult = "มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณ";
    private const string ChannelResult = "มีผลใหม่เกี่ยวกับการตรวจสอบช่องทางของแบรนด์คุณ";

    private const string Done = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM seller.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL
            UNION ALL SELECT 1 FROM notification.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL)
        """;

    private readonly DatabaseFixture _server = server;

    // Mailpit is shared, so each test has its own addresses.
    private readonly string _run = Guid.NewGuid().ToString("N");
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    private string First => $"first-{_run}@example.test";

    private string Second => $"second-{_run}@example.test";

    private string Owner => $"owner-{_run}@example.test";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync(First));
        (_brand, _, _owner) = await _api.BrandWithOwnerAsync(Database, _operator, Owner);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task SubmissionsReachEveryOperatorAndResultsReachTheOwnerWithoutDetails()
    {
        await _api.AddAsync(Second);
        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "correction_required", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });

        var channel = (await _owner.ExpectAsync(HttpStatusCode.OK, "channels", new { type = "website", address = Address })).Text("id")!;
        var refused = await WaitingCheckAsync(channel);
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{refused.Path}/refuse", new { reason = Reason });
        var verified = await WaitingCheckAsync(channel);
        // A wrong code decides nothing, so it tells nobody.
        await _operator.RefusedAsync(HttpStatusCode.BadRequest, "channel_code_wrong", $"{verified.Path}/verify",
            new { code = "CC-WRONG222", foundAt = "Footer" });
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{verified.Path}/verify", new { code = verified.Code, foundAt = "Footer" });
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/channels/{channel}/withdraw", new { reason = Reason });

        await using (var worker = MailWorker())
        {
            await worker.StartAsync(CancellationToken);
            await UntilAsync(Done);
            // The same events arrive a second time.
            await ExecuteAsync("UPDATE seller.outbox_messages SET processed_at = NULL");
            await ExecuteAsync("UPDATE notification.outbox_messages SET processed_at = NULL");
            await UntilAsync(Done);
            await worker.StopAsync(CancellationToken);
        }

        string[] details =
        [
            Reason, "Synthetic brand", "Synthetic Coffee", "Synthetic Contact", "Synthetic Road", "0100000000001",
            "contact@example.test", "shop.example.com", refused.Code, verified.Code, "WRONG222", "Footer"
        ];
        foreach (var address in (string[])[First, Second])
        {
            Assert.Equal(
                ["มีช่องทางของแบรนด์รอการตรวจสอบ", "มีช่องทางของแบรนด์รอการตรวจสอบ", "มีแบรนด์รอการตรวจสอบ", "มีแบรนด์รอการตรวจสอบ"],
                await SubjectsAsync(address, [.. details, _brand.ToString()]));
        }

        Assert.Equal(
            [ChannelResult, ChannelResult, ChannelResult, BrandResult, BrandResult, BrandResult],
            await SubjectsAsync(Owner, [.. details, _brand.ToString(), "approved", "correction", "withdraw"]));

        var notices = (await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(4, notices.Count);
        Assert.All(notices, notice => Assert.Equal(_brand, notice.GetProperty("brandId").GetGuid()));
        Assert.All(notices, notice => Assert.DoesNotContain(_brand.ToString(), notice.Text("body"), StringComparison.Ordinal));

        var stored = await QueryAsync("""
            SELECT payload::text FROM seller.outbox_messages UNION ALL SELECT payload::text FROM notification.outbox_messages
            UNION ALL SELECT to_jsonb(n)::text FROM notification.notices n UNION ALL SELECT to_jsonb(e)::text FROM notification.emails e
            """);
        AssertHoldsNone([.. details, "@example.test", "approved", "correction_required"], string.Join('\n', stored));
        Assert.Equal(["ChannelDecided 3", "ChannelSubmitted 2", "VerificationDecided 3", "VerificationSubmitted 2"], await QueryAsync("""
            SELECT concat(replace(initcap(replace(split_part(type, '.', 2), '_', ' ')), ' ', ''), ' ', count(*))
            FROM seller.outbox_messages GROUP BY type ORDER BY 1
            """));
    }

    [Fact]
    public async Task AResultGoesToWhoeverOwnsTheBrandWhenItIsSent()
    {
        var next = $"next-{_run}@example.test";
        await _api.EnrolledAsync(next, Area.Brand);
        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        await EndOwnershipAsync();
        await Database.JoinBrandAsync(_brand, next, "owner");

        await RunAsync();

        Assert.Equal([BrandResult], await SubjectsAsync(next));
        Assert.Empty(await SubjectsAsync(Owner));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });
        await EndOwnershipAsync();

        await RunAsync();

        Assert.Single(await SubjectsAsync(next));
        Assert.Equal("1", await ScalarAsync(
            "SELECT count(*)::text FROM notification.emails WHERE owner_brand_id IS NOT NULL AND skipped_at IS NOT NULL"));
        Assert.Equal("0", await ScalarAsync("SELECT count(*)::text FROM notification.outbox_messages WHERE failed_at IS NOT NULL"));

        Task EndOwnershipAsync() => ExecuteAsync(
            $"UPDATE seller.memberships SET ended_at = now(), ended_by = account_id WHERE brand_id = '{_brand}' AND ended_at IS NULL");
    }

    private async Task SubmittedAsync()
    {
        await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
    }

    private async Task<(string Path, string Code)> WaitingCheckAsync(string channel)
    {
        var code = (await _owner.ExpectAsync(HttpStatusCode.OK, $"channels/{channel}/checks")).Text("code")!;
        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"channels/{channel}/checks/submit");
        var shown = Assert.Single((await _operator.GetAsync($"brands/{_brand}/verification")).GetProperty("channels").EnumerateArray());
        return ($"brands/{_brand}/channels/{channel}/checks/{shown.GetProperty("check").Text("id")}", code);
    }

    /// <summary>The subjects of the mail for one address, in order. Fails if a message holds one of the details.</summary>
    private async Task<IEnumerable<string?>> SubjectsAsync(string address, params string[] details)
    {
        var messages = await Mailbox.ReadAsync(Database.Mailpit, address);
        foreach (var message in messages)
            AssertHoldsNone(details, $"{message.Text("Subject")}\n{message.Text("Text")}\n{message.Text("HTML")}");
        return messages.Select(message => message.Text("Subject")).Order(StringComparer.Ordinal);
    }

    private static void AssertHoldsNone(IEnumerable<string> details, string text)
    {
        foreach (var detail in details)
            Assert.DoesNotContain(detail, text, StringComparison.OrdinalIgnoreCase);
    }

    private async Task RunAsync()
    {
        await using var worker = MailWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(Done);
        await worker.StopAsync(CancellationToken);
    }

    private WebApplication MailWorker() => BuildWorker(configure: builder => builder.Configuration.AddInMemoryCollection(
    [
        new("Email:Provider", "smtp"), new("Email:Smtp:Host", "127.0.0.1"),
        new("Email:Smtp:Port", Database.Smtp.Port.ToString(CultureInfo.InvariantCulture)), new("Email:Smtp:Tls", "None"),
        new("Email:Smtp:SenderAddress", "no-reply@origin.test"), new("Email:Smtp:SendingHost", "origin.test")
    ]));
}
