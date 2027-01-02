using System.Net;
using System.Text.Json;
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

/// <summary>US-067 and US-068: the campaigns that a visitor gets for one opening of the home page.</summary>
public sealed class PublicCampaignTests(DatabaseFixture server) : OutboxTest(server), IAsyncLifetime
{
    private const string Story = "ข้อความสังเคราะห์สำหรับแคมเปญ";
    private const string Reason = "Synthetic reason for the owner";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private CompleteProduct _complete = null!;
    private Guid _product;
    private Guid _revision;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        (_complete, _revision) = await _owner.PassedProductAsync(_operator, _brand);
        _product = IdOf(_complete);
        await _operator.OpenCampaignsAsync(_brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-067-AC01 and AC04, and US-068-AC01: only the clock moves, and no worker runs.</summary>
    [Fact]
    public async Task EachTypeIsShownOnItsDaysOnly()
    {
        var image = await ImageAsync(0);
        await ApprovedAsync(Launch);
        await ApprovedAsync(Featured, 14);
        await SpotlightAsync(image);
        // Still waits, so nobody may learn about it.
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await _operator.OpenCampaignsAsync(otherBrand);
        await other.SentCampaignAsync(Launch, IdOf((await other.PassedProductAsync(_operator, otherBrand)).Product), _api.Day(1));
        var (firstDay, shop) = (_api.Day(1), $"shop-{_brand:N}");

        Assert.Equal("", Describe(await ReadAsync()));
        // The last second before midnight in Bangkok, and then midnight.
        _api.Clock.Advance(new DateTimeOffset(firstDay, TimeOnly.MinValue, TimeSpan.FromHours(7)) - _api.Clock.GetUtcNow() - TimeSpan.FromSeconds(1));
        Assert.Equal("", Describe(await ReadAsync()));
        _api.Clock.Advance(TimeSpan.FromSeconds(1));

        var shown = await ReadAsync();
        Assert.Equal("launch featured spotlight", Describe(shown));
        var product = new JsonObject
        {
            ["id"] = _product, ["brandId"] = _brand, ["slug"] = shop, ["brandName"] = "Synthetic Coffee", ["title"] = "ชาตัวอย่าง",
            ["category"] = "tea", ["primaryTaste"] = "fresh", ["notes"] = "หอม", ["coverImageId"] = _complete.ImageId
        };
        var province = shown.GetProperty("spotlight").GetProperty("brand").Text("province");
        Assert.False(string.IsNullOrEmpty(province));
        // Exactly these fields, so that no ID, reason or number of a campaign gets out.
        AssertJson(new JsonObject
        {
            ["launches"] = new JsonArray(new JsonObject { ["firstDay"] = $"{firstDay:yyyy-MM-dd}", ["product"] = product.DeepClone() }),
            ["featured"] = new JsonArray(product.DeepClone()),
            ["spotlight"] = new JsonObject
            {
                ["brand"] = new JsonObject { ["slug"] = shop, ["name"] = "Synthetic Coffee", ["province"] = province },
                ["imageId"] = image, ["imageAlt"] = "ภาพสวน", ["text"] = Story, ["products"] = new JsonArray(product.DeepClone())
            },
            ["season"] = null
        }, shown);

        _api.Clock.Advance(TimeSpan.FromDays(7) - TimeSpan.FromSeconds(1));
        Assert.Equal("launch featured spotlight", Describe(await ReadAsync()));
        _api.Clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal("featured", Describe(await ReadAsync()));
        _api.Clock.Advance(TimeSpan.FromDays(7));
        Assert.Equal("", Describe(await ReadAsync()));
    }

    /// <summary>US-068-AC02: one cause at a time, and another brand takes the turn.</summary>
    [Fact]
    public async Task ACampaignIsGoneWhileSomethingCannotBeShown()
    {
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var theirs = IdOf((await other.PassedProductAsync(_operator, otherBrand)).Product);
        await _operator.OpenCampaignsAsync(otherBrand);
        await StartTodayAsync(await ApprovedAsync(Featured));
        var their = await other.SentCampaignAsync(Featured, theirs, _api.Day(1));
        await _operator.ApproveCampaignAsync(otherBrand, their);
        await StartTodayAsync(their);
        await BothAsync();

        foreach (var target in (string[])["product", "brand"])
        {
            var action = await _operator.EnforceAsync(_brand, "restriction", target, target == "product" ? _product : null);
            await OnlyTheirsAsync();
            await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await BothAsync();
        }
        foreach (var activity in (string[])["campaigns", "public_publishing"])
        {
            await _operator.PauseAsync(activity, _brand);
            await OnlyTheirsAsync();
            await _operator.ReopenAsync(activity, 2, _brand);
            await BothAsync();
        }

        await LastActiveAsync("- interval '91 days'");
        await OnlyTheirsAsync();
        await LastActiveAsync("");
        await BothAsync();

        // A review that the version passes unchanged keeps the approval.
        var review = Listings.ReviewPath(_brand, _complete);
        await _operator.ReviewListingAsync(review, _revision, 2, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await OnlyTheirsAsync();
        await _operator.DecideListingAsync(review, _revision, "passed", version: 3).ExpectAsync(HttpStatusCode.NoContent);
        await BothAsync();

        // So does a new price, but nothing is left to show without a size.
        await OfferAsync(1, "99.00", "available");
        await BothAsync();
        await OfferAsync(2, "99.00", "discontinued");
        await OnlyTheirsAsync();
        await OfferAsync(3, "99.00", "available");
        await BothAsync();

        // Publishing it again makes another version, which nobody approved for the campaign.
        await _owner.PostAsync(_complete.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await OnlyTheirsAsync();
        // The draft followed the prices above, so its version rose.
        var version = (await _owner.GetAsync(_complete.Path)).GetProperty("version").GetInt32();
        Assert.NotEqual(_revision, await _owner.PublishListingAsync(_complete with { Edit = _complete.Edit with { Version = version } }));
        await OnlyTheirsAsync();

        async Task OnlyTheirsAsync()
        {
            for (var opening = 0; opening < 5; opening++)
                Assert.Equal([theirs], await FeaturedAsync());
        }

        // By chance one of them stays away 40 times in a row once in 500 billion runs.
        async Task BothAsync()
        {
            var seen = new HashSet<Guid>();
            for (var opening = 0; opening < 40 && seen.Count < 2; opening++)
                seen.Add(Assert.Single(await FeaturedAsync()));
            Assert.Equal(new HashSet<Guid> { _product, theirs }, seen);
        }
    }

    /// <summary>US-068-AC02 for the image.</summary>
    [Fact]
    public async Task ASpotlightIsGoneOnceItsImageLeavesTheStorefront()
    {
        var image = await ImageAsync(0);
        await StartTodayAsync(await SpotlightAsync(image));
        Assert.Equal("spotlight", Describe(await ReadAsync()));

        var next = await ImageAsync(1);
        Assert.NotEqual(image, next);

        Assert.Equal("", Describe(await ReadAsync()));
    }

    /// <summary>US-068-AC03 and AC04. The email is in ReviewNoticeTests.</summary>
    [Fact]
    public async Task ANewVersionIsShownOnlyOnceAnOperatorApprovedIt()
    {
        var campaign = await ApprovedAsync(Featured);
        await StartTodayAsync(campaign);
        Assert.Equal("fresh", Assert.Single(await TastesAsync()));
        await ApproveAgainAsync(3, _revision, HttpStatusCode.Conflict, "campaign_state_invalid");

        var second = await PublishNextAsync("ชาฉบับสอง");

        Assert.Empty(await TastesAsync());
        string[] changed = [$"product_changed {_product}"];
        Assert.Equal(changed, Problems(await _owner.GetAsync($"campaigns/{campaign}")));
        var page = await _operator.GetAsync(ReviewPath(_brand, campaign));
        Assert.Equal(changed, Problems(page));
        Assert.Equal(("approved", "ชาฉบับสอง"), (page.Text("status"), page.GetProperty("products")[0].Text("title")));
        Assert.Equal([campaign], await OutdatedAsync());

        // Nothing complete is left to approve while the product is hidden.
        var action = await _operator.EnforceAsync(_brand, "restriction", "product", _product);
        Assert.Empty(await OutdatedAsync());
        await ApproveAgainAsync(3, second, HttpStatusCode.Conflict, "campaign_not_showable");
        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);

        // Another version is published after the operator opened the page.
        var third = await PublishNextAsync("ชาฉบับสาม");
        await ApproveAgainAsync(3, second, HttpStatusCode.Conflict, "campaign_changed");
        Assert.Empty(await TastesAsync());
        await _operator.PauseAsync("campaigns", _brand);
        await ApproveAgainAsync(3, third, HttpStatusCode.Forbidden, "activity_unavailable");
        await _operator.ReopenAsync("campaigns", 2, _brand);
        await _operator.DecideCampaignAsync(_brand, campaign, "approved", version: 3, products: [new(_product, third)])
            .ExpectAsync(HttpStatusCode.NoContent);

        var shown = Assert.Single((await ReadAsync()).GetProperty("featured").EnumerateArray());
        Assert.Equal("ชาฉบับสาม", shown.Text("title"));
        // The new main taste moved it to another place, and the days stayed.
        Assert.NotEqual("fresh", shown.Text("primaryTaste"));
        Assert.Equal([$"{third} {shown.Text("primaryTaste")} {_api.Day(0):yyyy-MM-dd} 7"], await QueryAsync($"""
            SELECT concat_ws(' ', p.revision_id, p.taste, c.first_day, c.days) FROM campaigns.campaigns c
            JOIN campaigns.campaign_products p ON p.campaign_id = c.id WHERE c.id = '{campaign}'
            """));
        Assert.Empty(await OutdatedAsync());

        await _operator.DecideCampaignAsync(_brand, campaign, "stopped", Reason, version: 4).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await TastesAsync());

        Task ApproveAgainAsync(int version, Guid revision, HttpStatusCode status, string code) =>
            _operator.DecideCampaignAsync(_brand, campaign, "approved", version: version, products: [new(_product, revision)])
                .ExpectAsync(status, code);

        async Task<IEnumerable<string?>> TastesAsync() =>
            (await ReadAsync()).GetProperty("featured").EnumerateArray().Select(product => product.Text("primaryTaste"));

        async Task<IEnumerable<Guid>> OutdatedAsync()
        {
            var list = await _operator.GetAsync("campaigns?filter=outdated");
            Assert.Null(list.Text("nextCursor"));
            return list.GetProperty("items").EnumerateArray().Select(row => row.GetProperty("id").GetGuid());
        }

        static IEnumerable<string> Problems(JsonElement page) => page.GetProperty("problems").EnumerateArray()
            .Select(row => $"{row.Text("code")} {row.Text("productId")}");
    }

    /// <summary>US-068-AC03: a late event does not report a campaign that was approved again.</summary>
    [Fact]
    public async Task OnlyAVersionThatHidesACampaignIsReported()
    {
        var campaign = await ApprovedAsync(Featured);
        var second = await PublishNextAsync("ชาฉบับสอง");
        await _operator.DecideCampaignAsync(_brand, campaign, "approved", version: 3, products: [new(_product, second)])
            .ExpectAsync(HttpStatusCode.NoContent);
        // A review that the version passes unchanged publishes it again.
        var review = Listings.ReviewPath(_brand, _complete);
        await _operator.ReviewListingAsync(review, second, 1, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideListingAsync(review, second, "passed", version: 2).ExpectAsync(HttpStatusCode.NoContent);
        await RunWorkerAsync();
        Assert.Empty(await ReportsAsync());

        await PublishNextAsync("ชาฉบับสาม");
        await RunWorkerAsync();
        Assert.Equal([$"{campaign} {_brand}"], await ReportsAsync());

        // The same events arrive a second time.
        await ExecuteAsync("UPDATE catalogue.outbox_messages SET processed_at = NULL WHERE type LIKE 'catalogue.listing%'");
        await RunWorkerAsync();
        Assert.Single(await ReportsAsync());

        Task<IReadOnlyList<string>> ReportsAsync() => QueryAsync("""
            SELECT concat_ws(' ', aggregate_id, payload->>'brandId') FROM campaigns.outbox_messages
            WHERE type = 'campaigns.campaign_outdated.v1'
            """);

        async Task RunWorkerAsync()
        {
            await using var worker = BuildWorker();
            await worker.StartAsync(CancellationToken);
            await UntilAsync("SELECT 'done' WHERE NOT EXISTS (SELECT FROM catalogue.outbox_messages WHERE type LIKE 'catalogue.listing%' AND processed_at IS NULL)");
            await worker.StopAsync(CancellationToken);
        }
    }

    /// <summary>Publishes a new version with another main taste than the first one.</summary>
    private async Task<Guid> PublishNextAsync(string title)
    {
        var version = (await _owner.GetAsync(_complete.Path)).GetProperty("version").GetInt32();
        var edit = _complete.Edit with { Version = version, Title = title, PrimaryTaste = _complete.Edit.Tastes[1] };
        await _owner.PutAsync(_complete.Path, edit).ExpectAsync(HttpStatusCode.OK);
        return await _owner.PublishListingAsync(_complete with { Edit = edit with { Version = version + 1 } });
    }

    private async Task<Guid> ApprovedAsync(string type, int days = 7)
    {
        var campaign = await _owner.SentCampaignAsync(type, _product, _api.Day(1), days);
        await _operator.ApproveCampaignAsync(_brand, campaign);
        return campaign;
    }

    private async Task<Guid> SpotlightAsync(Guid image)
    {
        var campaign = (await _owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new
        {
            type = Spotlight, productIds = (Guid[])[_product], text = Story, imageId = image, firstDay = _api.Day(1), days = 7
        })).GetProperty("id").GetGuid();
        await _owner.SendCampaignAsync(campaign).ExpectAsync(HttpStatusCode.OK);
        await _operator.ApproveCampaignAsync(_brand, campaign);
        return campaign;
    }

    /// <summary>Publishes a storefront that shows one new image, and returns the image.</summary>
    private async Task<Guid> ImageAsync(int version)
    {
        var image = await StorefrontImageTests.AddAsync(_owner);
        var block = Part("story");
        (block["heading"], block["text"], block["imageId"], block["imageAlt"]) = ("หัวข้อ", "ข้อความ", image, "ภาพสวน");
        await SaveAsync(_owner, version, StorefrontTests.Content("cream", block));
        await RequestAsync(_owner, version + 1);
        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'done' WHERE NOT EXISTS (SELECT FROM content.publications WHERE status = 'pending')");
        await worker.StopAsync(CancellationToken);
        return image;
    }

    /// <summary>A request cannot start today, and a day later the sessions of this test would be over.</summary>
    private Task StartTodayAsync(Guid campaign) => DatabaseFixture.ExecuteAsync(Database.App,
        $"UPDATE campaigns.campaigns SET first_day = '{_api.Day(0):yyyy-MM-dd}' WHERE id = '{campaign}'");

    private Task LastActiveAsync(string change) => DatabaseFixture.ExecuteAsync(Database.Migrator,
        $"UPDATE seller.brands SET last_active_on = '{_api.Day(0):yyyy-MM-dd}'::date {change} WHERE id = '{_brand}'");

    private Task OfferAsync(int version, string priceThb, string availability) =>
        _owner.PutAsync($"{_complete.Path}/revisions/{_revision}/offers", new
        {
            offersVersion = version,
            variants = new[]
            {
                new { id = ((JsonElement)_complete.Edit.Variants[0]).GetProperty("id").GetGuid(), priceThb, availability }
            }
        }).ExpectAsync(HttpStatusCode.OK);

    private async Task<JsonElement> ReadAsync()
    {
        using var response = await _api.PublicGetAsync("campaigns");
        Assert.True(response.Headers.CacheControl?.NoStore);
        return await response.ExpectAsync(HttpStatusCode.OK);
    }

    private async Task<IEnumerable<Guid>> FeaturedAsync() => (await ReadAsync()).GetProperty("featured").EnumerateArray()
        .Select(product => product.GetProperty("id").GetGuid());

    /// <summary>The places that show something.</summary>
    private static string Describe(JsonElement campaigns) => string.Join(' ',
        campaigns.GetProperty("launches").EnumerateArray().Select(_ => "launch")
            .Concat(campaigns.GetProperty("featured").EnumerateArray().Select(_ => "featured"))
            .Concat(campaigns.GetProperty("spotlight").ValueKind == JsonValueKind.Null ? [] : ["spotlight"]));

    private static void AssertJson(JsonObject expected, JsonElement actual) =>
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(actual.GetRawText())), $"{expected}\n{actual}");
}
