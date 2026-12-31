using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontPublicationTests;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>TF-21 for storefronts and US-034: what the public and an operator get of an acknowledged version.</summary>
public sealed class PublishedStorefrontTests(DatabaseFixture server) : OutboxTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    private string AdminPath => $"brands/{_brand}/storefront";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>TF-21-TC01 to TC03, and US-032-AC01.</summary>
    [Fact]
    public async Task AnAddressWorksOnlyWhileTheAcknowledgedVersionMayBeShown()
    {
        var (logo, told, hidden, unused) = (await AddAsync(), await AddAsync(), await AddAsync(), await AddAsync());
        var hiddenStory = Story(hidden);
        hiddenStory["hidden"] = true;
        var content = StorefrontImageTests.WithLogo(logo);
        content["blocks"] = new JsonArray(Story(told), hiddenStory);
        await SaveAsync(_owner, 0, content);
        await RequestAsync(_owner, 1);
        await GoneAsync(logo);

        await AcknowledgeAsync();
        await ShownAsync(logo);
        await ShownAsync(told);
        await GoneAsync(hidden);
        await GoneAsync(unused);
        using (var part = await _api.PublicGetAsync(Address(logo), new RangeHeaderValue(0, 3)))
        {
            Assert.Equal(HttpStatusCode.OK, part.StatusCode);
            Assert.Equal(ImageTests.Png, await part.Content.ReadAsByteArrayAsync(CancellationToken));
            Assert.True(part.Headers.CacheControl is { Private: true, NoStore: true });
            Assert.Equal("nosniff", Assert.Single(part.Headers.GetValues("X-Content-Type-Options")));
        }

        foreach (var target in (string[])["storefront", "brand"])
        {
            var action = await _operator.EnforceAsync(_brand, "restriction", target);
            await GoneAsync(logo);
            await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await ShownAsync(logo);
        }

        await _operator.PauseAsync("public_publishing", _brand);
        await GoneAsync(logo);
        await _operator.ReopenAsync("public_publishing", 2, _brand);

        // Neither a draft nor a request changes what is public, and the library of the brand does not matter.
        await SaveAsync(_owner, 1, StorefrontTests.Content("stone", Story(told)));
        await _owner.DeleteAsync($"storefront/images/{logo}").ExpectAsync(HttpStatusCode.NoContent);
        await RequestAsync(_owner, 2);
        await ShownAsync(logo);

        await AcknowledgeAsync();
        await GoneAsync(logo);
        await ShownAsync(told);
    }

    /// <summary>US-034-AC01 and AC02.</summary>
    [Fact]
    public async Task ACorrectedVersionIsReadByTheOperatorAndShownOnceTheActionIsLifted()
    {
        await _operator.RawGetAsync(AdminPath).ExpectAsync(HttpStatusCode.NotFound, "storefront_not_published");
        var (first, corrected) = (await AddAsync(), await AddAsync());
        await PublishAsync(0, Story(first));
        var action = await _operator.EnforceAsync(_brand, "restriction", "storefront");
        await GoneAsync(first);

        await PublishAsync(1, Story(corrected));

        await GoneAsync(corrected);
        var read = await _operator.GetAsync(AdminPath);
        Assert.Equal(2, read.GetProperty("version").GetInt32());
        Assert.NotEqual(default, read.GetProperty("acknowledgedAt").GetDateTimeOffset());
        Assert.Equal(corrected, Assert.Single(read.GetProperty("blocks").EnumerateArray()).GetProperty("imageId").GetGuid());
        using (var image = await _operator.RawGetAsync($"{AdminPath}/images/{corrected}"))
            Assert.Equal(ImageTests.Png, await image.Content.ReadAsByteArrayAsync(CancellationToken));
        await _operator.RawGetAsync($"{AdminPath}/images/{first}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");

        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
        await ShownAsync(corrected);
    }

    /// <summary>An operator can still read the storefront of a hidden brand, but nothing in it qualifies.</summary>
    [Fact]
    public async Task TheOperatorSeesOnlyTheFactsThatHoldNow()
    {
        var (product, _) = await _owner.PassedProductAsync(_operator, _brand);
        var id = Guid.Parse(product.Path["products/".Length..]);
        var channel = await _owner.AddChannelAsync();
        var (products, contact, hidden) = (Part("products"), Part("contact"), Announcement());
        products["productIds"] = new JsonArray(id);
        contact["channelIds"] = new JsonArray(channel);
        hidden["hidden"] = true;
        await PublishAsync(0, products, hidden, contact);

        var shown = await _operator.GetAsync(AdminPath);
        Assert.Equal("Synthetic Coffee", shown.Text("publicName"));
        Assert.Equal(["products 1", "contact 1"], Describe(shown));
        Assert.Empty(shown.GetProperty("omitted").EnumerateArray());

        await _operator.EnforceAsync(_brand, "restriction", "brand");

        var suspended = await _operator.GetAsync(AdminPath);
        var registered = await ScalarAsync($"SELECT name FROM seller.brands WHERE id = '{_brand}'");
        Assert.Equal(registered, suspended.Text("publicName"));
        Assert.Equal(["products 0", "contact 0"], Describe(suspended));
        Assert.Equal([$"product {id}", $"channel {channel}"], suspended.GetProperty("omitted").EnumerateArray()
            .Select(item => $"{item.Text("kind")} {item.Text("id")}"));

        static IEnumerable<string> Describe(JsonElement storefront) =>
            storefront.GetProperty("blocks").EnumerateArray().Select(block =>
                $"{block.Text("type")} {block.GetProperty(block.Text("type") == "contact" ? "channels" : "products").GetArrayLength()}");
    }

    private Task<Guid> AddAsync() => StorefrontImageTests.AddAsync(_owner);

    private static JsonObject Story(Guid image)
    {
        var story = Part("story");
        (story["heading"], story["text"], story["imageId"], story["imageAlt"]) = ("หัวข้อ", "ข้อความ", image, "ภาพ");
        return story;
    }

    private async Task PublishAsync(int version, params JsonNode[] blocks)
    {
        await SaveAsync(_owner, version, StorefrontTests.Content("cream", blocks));
        await RequestAsync(_owner, version + 1);
        await AcknowledgeAsync();
    }

    /// <summary>Runs the worker until it has decided about the request that waits.</summary>
    private async Task AcknowledgeAsync()
    {
        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'done' WHERE NOT EXISTS (SELECT FROM content.publications WHERE status = 'pending')");
        await worker.StopAsync(CancellationToken);
        Assert.Equal("acknowledged", await ScalarAsync(
            "SELECT status FROM content.publications ORDER BY generation DESC LIMIT 1"));
    }

    private string Address(Guid image) => $"brands/{_brand}/storefront/images/{image}";

    private async Task ShownAsync(Guid image)
    {
        using var response = await _api.PublicGetAsync(Address(image));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task GoneAsync(Guid image) =>
        _api.PublicGetAsync(Address(image)).ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
}
