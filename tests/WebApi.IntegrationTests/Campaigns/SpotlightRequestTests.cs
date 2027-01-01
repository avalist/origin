using System.Net;
using System.Text.Json.Nodes;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Content;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Campaigns.CampaignRequests;
using static Origin.WebApi.IntegrationTests.Content.StorefrontPublicationTests;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Campaigns;

/// <summary>US-064 with an image, which comes from the published storefront, and the notice about a sent request.</summary>
public sealed class SpotlightRequestTests(DatabaseFixture server) : OutboxTest(server), IAsyncLifetime
{
    private const string Story = "ข้อความสังเคราะห์สำหรับแคมเปญ";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        await _operator.OpenCampaignsAsync(_brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-064-AC01 and AC02 for images.</summary>
    [Fact]
    public async Task ASpotlightShowsAnImageOfThePublishedStorefrontAndReachesTheOperators()
    {
        var product = IdOf((await _owner.PassedProductAsync(_operator, _brand)).Product);
        var (logo, banner, told, unused) = (await AddAsync(), await AddAsync(), await AddAsync(), await AddAsync());
        var content = StorefrontImageTests.WithLogo(logo);
        content["theme"]!["bannerImageId"] = banner;
        var block = Part("story");
        (block["heading"], block["text"], block["imageId"], block["imageAlt"]) = ("หัวข้อ", "ข้อความ", told, "ภาพสวน");
        content["blocks"] = new JsonArray(block);
        await SaveAsync(_owner, 0, content);
        Assert.Empty(await ImagesAsync());
        await RequestAsync(_owner, 1);
        await RunWorkerAsync();

        Assert.Equal([$"{told} ภาพสวน", $"{banner} "], await ImagesAsync());
        using (var image = await _owner.RawGetAsync($"campaigns/images/{told}"))
            Assert.Equal(ImageTests.Png, await image.Content.ReadAsByteArrayAsync(CancellationToken));
        foreach (var hidden in (Guid[])[logo, unused])
        {
            await _owner.RawGetAsync($"campaigns/images/{hidden}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
            await _owner.RefusedAsync(HttpStatusCode.Conflict, "campaign_not_showable", "campaigns",
                new { type = Spotlight, imageId = hidden });
        }

        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await _operator.OpenCampaignsAsync(otherBrand);
        await other.RawGetAsync($"campaigns/images/{told}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        await other.RefusedAsync(HttpStatusCode.Conflict, "campaign_not_showable", "campaigns", new { type = Spotlight, imageId = told });

        var draft = await _owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new
        {
            type = Spotlight, productIds = (Guid[])[product], text = Story, imageId = told, firstDay = _api.Day(1), days = 7
        });
        var sent = await _owner.ExpectAsync(HttpStatusCode.OK, $"campaigns/{draft.Text("id")}/send", new { version = 1 });
        Assert.Equal((Story, "ภาพสวน"), (sent.Text("text"), sent.Text("imageAlt")));
        var review = ReviewPath(_brand, draft.GetProperty("id").GetGuid());
        Assert.Equal((Story, "ภาพสวน"), ((await _operator.GetAsync(review)).Text("text"), (await _operator.GetAsync(review)).Text("imageAlt")));
        using (var image = await _operator.RawGetAsync(review + "/image"))
            Assert.Equal(ImageTests.Png, await image.Content.ReadAsByteArrayAsync(CancellationToken));
        await RunWorkerAsync();

        var notice = (await _operator.GetAsync("notices")).GetProperty("items").EnumerateArray()
            .Single(item => item.Text("activity") == "campaigns");
        Assert.Equal(("มีแคมเปญรอการตรวจสอบ", _brand), (notice.Text("title"), notice.GetProperty("brandId").GetGuid()));
        Assert.DoesNotContain(Story, string.Join('\n', await QueryAsync(
            "SELECT to_jsonb(r)::text FROM audit.records r UNION ALL SELECT payload::text FROM campaigns.outbox_messages")),
            StringComparison.Ordinal);
    }

    private Task<Guid> AddAsync() => StorefrontImageTests.AddAsync(_owner);

    private async Task<IEnumerable<string>> ImagesAsync() =>
        (await _owner.GetAsync("campaigns/options")).GetProperty("images").EnumerateArray()
            .Select(image => $"{image.Text("id")} {image.Text("alt")}");

    /// <summary>Runs the worker until no publication, event or notice waits.</summary>
    private async Task RunWorkerAsync()
    {
        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync("""
            SELECT 'done' WHERE NOT EXISTS (SELECT FROM content.publications WHERE status = 'pending')
                AND NOT EXISTS (SELECT FROM campaigns.outbox_messages WHERE processed_at IS NULL)
            """);
        await worker.StopAsync(CancellationToken);
    }
}
