using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>Saves and reads a storefront through the API, with the real CMS behind it.</summary>
public sealed class StorefrontTests(DatabaseFixture server) : DatabaseTest(server)
{
    private const string Path = "storefront";

    private readonly DatabaseFixture _server = server;

    /// <summary>US-021-AC01 and TF-11-TC09.</summary>
    [Fact]
    public async Task AThemeAndTextBlocksAreReadBackExactly()
    {
        var cms = await _server.GetCmsAsync();
        await using var api = Api(cms);
        var (brand, _, owner) = await SellerAsync(api);
        var first = await owner.GetAsync(Path);
        Assert.Equal((0, "cream", 0), (Version(first), first.GetProperty("content").GetProperty("theme").Text("palette"),
            first.GetProperty("content").GetProperty("blocks").GetArrayLength()));

        var content = Content("forest", Hero("กาแฟ \"ดอย\" 😀", "หนึ่ง\nสอง <3"), Announcement("เปิดวันจันทร์"));
        AssertContent(content, await SaveAsync(owner, 0, content));
        AssertContent(content, await owner.GetAsync(Path));

        // The order changes, and an optional text and a block go away.
        var changed = Content("stone", content["blocks"]![1]!, Without(content["blocks"]![0]!, "text"));
        Assert.Equal(2, Version(await SaveAsync(owner, 1, changed)));
        AssertContent(changed, await owner.GetAsync(Path));

        var traces = await QueryAsync($"""
            SELECT trace_id FROM audit.records WHERE action = 'storefront.saved' AND target_id = '{brand}' ORDER BY occurred_at
            """);
        Assert.Equal(2, traces.Count);
        await AssertLoggedAsync(cms, traces[0], "content.create");
        await AssertLoggedAsync(cms, traces[1], "content.update");
    }

    /// <summary>US-021-AC03 and US-022-AC02. The unit tests cover the other rules.</summary>
    [Fact]
    public async Task ARefusedSaveNamesTheFieldAndChangesNothing()
    {
        await using var api = Api(await _server.GetCmsAsync());
        var (_, _, owner) = await SellerAsync(api);
        var content = Content("indigo", Hero("หัวข้อ"));
        await SaveAsync(owner, 0, content);

        var image = Content("cream", Hero("หัวข้อ"));
        image["theme"]!["logoImageId"] = Guid.CreateVersion7();
        var extra = Content("cream", Hero("หัวข้อ"));
        extra["blocks"]![0]!["onclick"] = "x";
        foreach (var (broken, field, code) in new (JsonObject, string?, string)[]
                 {
                     (Content("neon"), "theme.palette", "palette_unknown"),
                     (Content("#ffffff"), "theme.palette", "palette_unknown"),
                     (Content("cream", Hero("<b>x</b>")), "blocks[0].heading", "text_markup"),
                     (image, "theme.logoImageId", "image_unknown"),
                     (extra, null, "bad_request")
                 })
        {
            using var response = await PutAsync(owner, 1, broken);
            var problem = await response.ExpectAsync(HttpStatusCode.BadRequest);
            Assert.Equal(code, field is null
                ? problem.Text("code") : problem.GetProperty("errors").GetProperty(field)[0].Text("code"));
        }

        var current = await owner.GetAsync(Path);
        Assert.Equal(1, Version(current));
        AssertContent(content, current);
    }

    /// <summary>US-022-AC05 and TF-11-TC05.</summary>
    [Fact]
    public async Task OfTwoSavesAtOnceOneIsRecordedAndARepeatReturnsItsResult()
    {
        await using var api = Api(await _server.GetCmsAsync());
        var (_, _, owner) = await SellerAsync(api);
        var saves = ((string[])["stone", "straw"]).Select(palette => (Id: Guid.CreateVersion7(), Content: Content(palette))).ToArray();

        var responses = await Task.WhenAll(saves.Select(save => PutAsync(owner, 0, save.Content, save.Id)));

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(response => response.StatusCode).Order());
        var winner = saves[Array.FindIndex(responses, response => response.StatusCode == HttpStatusCode.OK)];
        var refused = responses.Single(response => response.StatusCode == HttpStatusCode.Conflict);
        Assert.Equal("storefront_changed", (await refused.ExpectAsync(HttpStatusCode.Conflict)).Text("code"));

        await SaveAsync(owner, 1, Content("indigo"));
        // The answer of the first save arrives late, so the browser sends it again.
        Assert.Equal(1, Version(await SaveAsync(owner, 0, winner.Content, winner.Id)));
        await PutAsync(owner, 0, Content("forest"), winner.Id).ExpectAsync(HttpStatusCode.Conflict, "save_id_reused");
        Assert.Equal(2, Version(await owner.GetAsync(Path)));
        Assert.Equal(["1", "2"], await QueryAsync("SELECT number::text FROM content.storefront_versions ORDER BY number"));
    }

    /// <summary>TF-11-TC05. The CMS stored the content, but the API stopped before it recorded the version.</summary>
    [Fact]
    public async Task ASaveWhoseAnswerWasLostIsFoundAgain()
    {
        var cms = await _server.GetCmsAsync();
        await using var api = Api(cms);
        var (brand, _, owner) = await SellerAsync(api);
        var (saveId, content) = (Guid.CreateVersion7(), Content("straw", Hero("หัวข้อ")));
        var stored = content.DeepClone().AsObject();
        stored["brandId"] = brand;
        stored["saveId"] = saveId;
        var block = stored["blocks"]![0]!.AsObject();
        block.Remove("type");
        block["blockType"] = "hero";
        var document = (await CmsAsync(cms, brand, HttpMethod.Post, "", stored)).GetProperty("doc").GetProperty("id").GetGuid();

        await PutAsync(owner, 0, Content("cream"), saveId).ExpectAsync(HttpStatusCode.Conflict, "save_id_reused");
        await SaveAsync(owner, 0, content, saveId);

        AssertContent(content, await owner.GetAsync(Path));
        var versions = await CmsAsync(cms, brand, HttpMethod.Get, $"/versions?documentId={document}&saveId={saveId}");
        Assert.Equal([versions.GetProperty("docs").EnumerateArray().Single().Text("id")!],
            await QueryAsync("SELECT cms_version_id::text FROM content.storefront_versions"));
    }

    /// <summary>TF-11-TC04 and TC08.</summary>
    [Fact]
    public async Task ContentIsUnavailableWhileTheCmsIsDownAndTheSameAfterwards()
    {
        var clock = new TestClock();
        var content = Content("forest", Hero("ก่อนปิด"));
        var (lost, next) = (Guid.CreateVersion7(), Content("stone"));
        Operator account;
        Guid brand;
        await using (var cms = await _server.StartCmsAsync())
        await using (var api = Api(cms, clock))
        {
            (brand, account, var owner) = await SellerAsync(api);
            await SaveAsync(owner, 0, content);
            await cms.DisposeAsync();

            using var read = await owner.RawGetAsync(Path);
            Assert.Equal("cms_unavailable", (await read.ExpectAsync(HttpStatusCode.ServiceUnavailable)).Text("code"));
            await PutAsync(owner, 1, next, lost).ExpectAsync(HttpStatusCode.ServiceUnavailable, "cms_unavailable");
            Assert.Equal(HttpStatusCode.OK, await owner.StatusAsync("access"));
        }

        var restarted = await _server.GetCmsAsync();
        await using var later = Api(restarted, clock);
        var again = await later.SignedInAsync(account);
        AssertContent(content, await again.GetAsync(Path));
        Assert.Equal(2, Version(await SaveAsync(again, 1, next, lost)));

        // The first version stays exact after a later save.
        var version = Assert.Single(await QueryAsync("SELECT cms_version_id::text FROM content.storefront_versions WHERE number = 1"));
        var first = await CmsAsync(restarted, brand, HttpMethod.Get, $"/versions/{version}");
        Assert.Equal("ก่อนปิด", first.GetProperty("version").GetProperty("blocks")[0].Text("heading"));
    }

    /// <summary>US-021-AC05.</summary>
    [Fact]
    public async Task OnlyAnApprovedBrandAndPeopleWithTheRightReachTheirOwnStorefront()
    {
        await using var api = Api(await _server.GetCmsAsync());
        var (brand, _, owner) = await SellerAsync(api);
        await SaveAsync(owner, 0, Content("forest"));

        var administrator = await api.SignedInAsync(await api.EnrolledAsync("second-operator@example.test"));
        var editor = await StaffAsync(api, brand, "editor@example.test", BrandRights.StorefrontManage);
        var other = await StaffAsync(api, brand, "other@example.test", BrandRights.ProductsManage);
        var (otherBrand, _, stranger) = await api.BrandWithOwnerAsync(Database, administrator, "stranger@example.test");

        Assert.Equal(1, Version(await editor.GetAsync(Path)));
        Assert.Equal(HttpStatusCode.Forbidden, await other.StatusAsync(Path));
        await PutAsync(other, 1, Content("cream")).ExpectAsync(HttpStatusCode.Forbidden);
        // The other brand is not approved yet. Afterwards it has a storefront of its own.
        await PutAsync(stranger, 0, Content("cream")).ExpectAsync(HttpStatusCode.Forbidden, "storefront_scope_denied");
        await stranger.CompleteDraftAsync();
        await stranger.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await administrator.DecideAsync(otherBrand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(0, Version(await stranger.GetAsync(Path)));

        await administrator.PauseAsync("brand_onboarding", brand);
        using var paused = await editor.RawGetAsync(Path);
        Assert.Equal("activity_unavailable", (await paused.ExpectAsync(HttpStatusCode.Forbidden)).Text("code"));
        await PutAsync(owner, 1, Content("cream")).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
    }

    /// <summary>TF-11-TC07, for reading.</summary>
    [Fact]
    public async Task ContentThatDoesNotMatchItsRecordIsNeverReturned()
    {
        await using var api = Api(await _server.GetCmsAsync());
        var (_, _, owner) = await SellerAsync(api);
        await SaveAsync(owner, 0, Content("forest", Hero("marker-heading")));
        // The API's own login may not change a recorded version.
        await DatabaseFixture.ExecuteAsync(Database.Migrator, $"UPDATE content.storefront_versions SET content_hash = '{new string('0', 64)}'");

        using var response = await owner.RawGetAsync(Path);

        var problem = await response.ExpectAsync(HttpStatusCode.ServiceUnavailable);
        Assert.Equal("cms_content_invalid", problem.Text("code"));
        Assert.DoesNotContain("marker", problem.GetRawText(), StringComparison.Ordinal);
    }

    private AdminApi Api(CmsProcess cms, TestClock? clock = null) =>
        Database.ApiWithFiles(_server, clock, builder => UseCms(builder, cms));

    internal static void UseCms(IWebHostBuilder builder, CmsProcess cms) => builder
        .UseSetting("Cms:Endpoint", cms.Client.BaseAddress!.ToString()).UseSetting("Cms:Key", CmsProcess.Key);

    private async Task<(Guid Brand, Operator Account, AdminBrowser Owner)> SellerAsync(AdminApi api) =>
        await api.ApprovedSellerAsync(Database, await api.SignedInAsync(await api.EnrolledAsync()));

    private async Task<AdminBrowser> StaffAsync(AdminApi api, Guid brand, string email, string right)
    {
        var account = await api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(brand, email, "staff", right);
        return await api.SignedInAsync(account);
    }

    internal static Task<HttpResponseMessage> PutAsync(AdminBrowser browser, int version, JsonObject content, Guid? saveId = null) =>
        browser.PutAsync(Path, new { version, saveId = saveId ?? Guid.CreateVersion7(), content });

    internal static async Task<JsonElement> SaveAsync(AdminBrowser browser, int version, JsonObject content, Guid? saveId = null)
    {
        using var response = await PutAsync(browser, version, content, saveId);
        return await response.ExpectAsync(HttpStatusCode.OK);
    }

    /// <summary>Calls the CMS as the API does.</summary>
    private static async Task<JsonElement> CmsAsync(CmsProcess cms, Guid brand, HttpMethod method, string path, JsonObject? body = null)
    {
        using var request = new HttpRequestMessage(method, new Uri($"/api/storefront-contents{path}", UriKind.Relative));
        request.Headers.Add("X-Cms-Key", CmsProcess.Key);
        request.Headers.Add("X-Cms-Brand", brand.ToString());
        if (body is not null)
            request.Content = JsonContent.Create(body);
        using var response = await cms.Client.SendAsync(request, CancellationToken);
        return await response.ExpectAsync(method == HttpMethod.Post ? HttpStatusCode.Created : HttpStatusCode.OK);
    }

    /// <summary>The line can arrive just after the answer.</summary>
    private static async Task AssertLoggedAsync(CmsProcess cms, string trace, string operation)
    {
        bool IsLogged() => cms.Output.Split('\n').Any(line =>
            line.Contains(trace, StringComparison.Ordinal) && line.Contains(operation, StringComparison.Ordinal));

        for (var attempt = 0; attempt < 50 && !IsLogged(); attempt++)
            await Task.Delay(100, CancellationToken);
        Assert.True(IsLogged(), $"The CMS logged no {operation} for the trace of the request.");
    }

    private static int Version(JsonElement storefront) => storefront.GetProperty("version").GetInt32();

    private static void AssertContent(JsonObject expected, JsonElement storefront)
    {
        var actual = storefront.GetProperty("content").GetRawText();
        Assert.True(JsonNode.DeepEquals(expected, JsonNode.Parse(actual)), actual);
    }

    internal static JsonObject Content(string palette, params JsonNode[] blocks) => new()
    {
        ["schemaVersion"] = 1,
        ["theme"] = new JsonObject { ["palette"] = palette },
        ["blocks"] = new JsonArray([.. blocks.Select(block => block.DeepClone())])
    };

    private static JsonObject Hero(string heading, string? text = null)
    {
        var block = new JsonObject { ["id"] = Guid.CreateVersion7(), ["type"] = "hero", ["schemaVersion"] = 1, ["heading"] = heading };
        if (text is not null)
            block["text"] = text;
        return block;
    }

    private static JsonObject Announcement(string text) =>
        new() { ["id"] = Guid.CreateVersion7(), ["type"] = "announcement", ["schemaVersion"] = 1, ["text"] = text };

    private static JsonObject Without(JsonNode block, string field)
    {
        var copy = block.DeepClone().AsObject();
        copy.Remove(field);
        return copy;
    }

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
