using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Origin.WebApi.IntegrationTests.Campaigns;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Notification;

/// <summary>
/// The notices of US-011-AC01, AC02 and US-014-AC02, and TF-08-TC04 for events: from the API, through the real worker,
/// to operators and to the owner.
/// </summary>
public sealed class ReviewNoticeTests(DatabaseFixture server) : OutboxTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the owner";
    private const string Address = "https://shop.example.com/";
    private const string BrandResult = "มีผลใหม่เกี่ยวกับการตรวจสอบแบรนด์ของคุณ";
    private const string ChannelResult = "มีข่าวเกี่ยวกับช่องทางของแบรนด์คุณ";
    private const string CampaignNews = "มีข่าวเกี่ยวกับแคมเปญของแบรนด์คุณ";
    private const string CampaignOutdated = "มีแคมเปญต้องอนุมัติอีกครั้ง";
    private const string BrandNews = "มีข่าวเกี่ยวกับแบรนด์ของคุณ";

    // A check for inactivity waits for months, unless a test makes it due. The cleanup of images in catalogue waits too.
    private const string Done = """
        SELECT 'done' WHERE NOT EXISTS (
            SELECT 1 FROM seller.outbox_messages
            WHERE processed_at IS NULL AND failed_at IS NULL AND (type <> 'seller.brand_inactivity_check.v1' OR next_attempt_at <= now())
            UNION ALL SELECT 1 FROM catalogue.outbox_messages
            WHERE processed_at IS NULL AND failed_at IS NULL AND type LIKE 'catalogue.listing%'
            UNION ALL SELECT 1 FROM campaigns.outbox_messages WHERE processed_at IS NULL AND failed_at IS NULL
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

        // A live channel tells nobody. One that is in review already tells operators nothing new.
        var channel = await _owner.AddChannelAsync();
        await _operator.ReviewChannelAsync(_brand, channel, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PutAsync($"channels/{channel}", new { address = "https://second.example.com/" }).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideChannelAsync(_brand, channel, "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PutAsync($"channels/{channel}", new { address = Address }).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideChannelAsync(_brand, channel, "passed").ExpectAsync(HttpStatusCode.NoContent);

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
            "contact@example.test", "shop.example.com", "second.example.com"
        ];
        foreach (var address in (string[])[First, Second])
        {
            Assert.Equal(
                ["มีช่องทางของแบรนด์อยู่ระหว่างตรวจสอบ", "มีแบรนด์รอการตรวจสอบ", "มีแบรนด์รอการตรวจสอบ"],
                await SubjectsAsync(address, [.. details, _brand.ToString()]));
        }

        Assert.Equal(
            [ChannelResult, ChannelResult, ChannelResult, BrandResult, BrandResult, BrandResult],
            await SubjectsAsync(Owner, [.. details, _brand.ToString(), "approved", "correction", "withdraw", "refused", "passed"]));

        var notices = (await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray().ToList();
        Assert.Equal(3, notices.Count);
        Assert.All(notices, notice => Assert.Equal(_brand, notice.GetProperty("brandId").GetGuid()));
        Assert.All(notices, notice => Assert.DoesNotContain(_brand.ToString(), notice.Text("body"), StringComparison.Ordinal));

        var stored = await QueryAsync("""
            SELECT payload::text FROM seller.outbox_messages UNION ALL SELECT payload::text FROM notification.outbox_messages
            UNION ALL SELECT to_jsonb(n)::text FROM notification.notices n UNION ALL SELECT to_jsonb(e)::text FROM notification.emails e
            """);
        AssertHoldsNone([.. details, "@example.test", "approved", "correction_required"], string.Join('\n', stored));
        Assert.Equal(["ChannelDecided 3", "ChannelSubmitted 1", "VerificationDecided 3", "VerificationSubmitted 2"], await QueryAsync("""
            SELECT concat(replace(initcap(replace(split_part(type, '.', 2), '_', ' ')), ' ', ''), ' ', count(*))
            FROM seller.outbox_messages WHERE type <> 'seller.brand_inactivity_check.v1' GROUP BY type ORDER BY 1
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

    /// <summary>US-032-AC01. The owner hears about an action and its end, and operators about neither.</summary>
    [Fact]
    public async Task AnActionAndItsEndReachOnlyTheOwnerWithoutDetails()
    {
        var action = await _operator.EnforceAsync(_brand, "restriction", "brand");
        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);

        await RunAsync();

        Assert.Equal([BrandNews, BrandNews], await SubjectsAsync(
            Owner, Enforcements.Reason, Enforcements.Note, Enforcements.LiftReason, "Synthetic brand", "restriction", _brand.ToString()));
        Assert.Empty(await SubjectsAsync(First));
        Assert.Equal(["1", "2"], await QueryAsync(
            $"SELECT aggregate_version::text FROM seller.outbox_messages WHERE aggregate_id = '{action}' ORDER BY 1"));
    }

    /// <summary>US-065-AC02 and AC06, and US-068-AC03 and AC06.</summary>
    [Fact]
    public async Task NewsAboutACampaignReachesTheOwnerAndOperatorsWithoutDetails()
    {
        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PutAsync("shop-address", new { slug = $"shop-{_brand:N}" }).ExpectAsync(HttpStatusCode.NoContent);
        var (complete, _) = await _owner.PassedProductAsync(_operator, _brand);
        var product = CampaignRequests.IdOf(complete);
        await _operator.OpenCampaignsAsync(_brand);
        var campaign = await _owner.SentCampaignAsync(CampaignRequests.Featured, product, _api.Day(1));
        await _operator.DecideCampaignAsync(_brand, campaign, "returned", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.SendCampaignAsync(campaign, 3).ExpectAsync(HttpStatusCode.OK);
        await _operator.ApproveCampaignAsync(_brand, campaign, 4);
        await _owner.PutAsync(complete.Path, complete.Edit with { Title = "ชาแก้ไข" }).ExpectAsync(HttpStatusCode.OK);
        await _owner.PublishListingAsync(complete with { Edit = complete.Edit with { Version = complete.Version + 1 } });
        await RunAsync();
        await _operator.DecideCampaignAsync(_brand, campaign, "stopped", Reason, version: 5).ExpectAsync(HttpStatusCode.NoContent);

        await RunAsync();

        string[] details = [Reason, "Synthetic brand", "Synthetic Coffee", "ชาตัวอย่าง", "ชาแก้ไข", _brand.ToString(), campaign.ToString()];
        var news = await SubjectsAsync(Owner, [.. details, "approved", "returned", "stopped"]);
        Assert.Equal([CampaignNews, CampaignNews, CampaignNews], news.Where(subject => subject == CampaignNews));
        Assert.Single(await SubjectsAsync(First, details), subject => subject == CampaignOutdated);
        var notice = (await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray()
            .Single(row => row.Text("title") == CampaignOutdated);
        Assert.Equal(("campaigns", "campaign_outdated", _brand),
            (notice.Text("activity"), notice.Text("template"), notice.GetProperty("brandId").GetGuid()));
        AssertHoldsNone(details, notice.Text("body")!);
    }

    /// <summary>US-055-AC02 and AC03, with checks that are made due early.</summary>
    [Fact]
    public async Task TheOwnerOfAnUnusedBrandIsWarnedAndToldOnce()
    {
        // Without a published product there is nothing to say.
        await _owner.GetAsync("access");
        await RunChecksAsync();
        Assert.Empty(await SubjectsAsync(Owner));

        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PassedProductAsync(_operator, _brand);
        await RunAsync();
        var before = (await SubjectsAsync(Owner)).Count(subject => subject == BrandNews);
        Assert.Equal(0, before);

        await ExecuteAsync("UPDATE seller.brands SET last_active_on = last_active_on - 1");
        await _owner.GetAsync("access");
        await RunChecksAsync();
        Assert.Equal([BrandNews], await NewsAsync());
        await RunChecksAsync();
        Assert.Equal([BrandNews, BrandNews], await NewsAsync());
        await RunChecksAsync();
        Assert.Equal([BrandNews, BrandNews], await NewsAsync());
        Assert.Equal(["1", "2"], await QueryAsync(
            "SELECT aggregate_version::text FROM seller.outbox_messages WHERE type = 'seller.brand_inactive.v1' ORDER BY 1"));

        // A check of an earlier day finds newer activity and says nothing.
        await ExecuteAsync("UPDATE seller.brands SET last_active_on = last_active_on - 1");
        await _owner.GetAsync("access");
        await ExecuteAsync("UPDATE seller.brands SET last_active_on = last_active_on + 1");
        await RunChecksAsync();
        Assert.Equal([BrandNews, BrandNews], await NewsAsync());

        async Task<IEnumerable<string?>> NewsAsync() =>
            (await SubjectsAsync(Owner, "Synthetic brand", "ชาตัวอย่าง", _brand.ToString())).Where(subject => subject == BrandNews);

        async Task RunChecksAsync()
        {
            await ExecuteAsync("UPDATE seller.outbox_messages SET next_attempt_at = now() WHERE type = 'seller.brand_inactivity_check.v1'");
            await RunAsync();
        }
    }

    private async Task SubmittedAsync()
    {
        await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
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
