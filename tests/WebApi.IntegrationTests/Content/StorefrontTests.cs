using System.Net;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Npgsql;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>Saves and reads a storefront through the API.</summary>
public sealed class StorefrontTests(DatabaseFixture server) : DatabaseTest(server)
{
    private const string Path = "storefront/draft";
    private const string Earlier = "storefront";

    private readonly DatabaseFixture _server = server;

    /// <summary>US-021-AC01 and TF-11-TC09.</summary>
    [Fact]
    public async Task AThemeAndTextBlocksAreReadBackExactly()
    {
        await using var api = Api();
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
        Assert.All(traces, trace => Assert.NotEmpty(trace));
    }

    /// <summary>TF-11-TC12 and US-022-AC07.</summary>
    [Fact]
    public async Task HiddenAndUnfinishedPartsAreReadBackExactly()
    {
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        var first = await owner.GetAsync(Path);
        Assert.Equal("Synthetic Coffee", first.Text("publicName"));
        Assert.Equal(["products", "story", "gallery"], first.GetProperty("templates").EnumerateArray().Select(code => code.GetString()));

        var image = await StorefrontImageTests.AddAsync(owner);
        var hidden = Announcement("เปิดวันจันทร์");
        hidden["hidden"] = true;
        var gallery = Part("gallery");
        gallery["images"] = new JsonArray(new JsonObject { ["imageId"] = image, ["alt"] = "" });
        var story = Part("story");
        story["imageId"] = image;
        var content = Templated("gallery", hidden, Part("hero"), gallery, Part("products"), story, Part("contact"));

        AssertContent(content, await SaveAsync(owner, 0, content));
        AssertContent(content, await owner.GetAsync(Path));

        // Showing a part again, and going without a template, leave nothing behind.
        var changed = Content("cream", Without(hidden, "hidden"), Part("gallery"));
        await SaveAsync(owner, 1, changed);
        AssertContent(changed, await owner.GetAsync(Path));

        await PutAsync(owner, 2, Templated("story", hidden, Announcement("x"))).ExpectAsync(HttpStatusCode.BadRequest);
    }

    /// <summary>TF-11-TC11. The hash was calculated outside .NET, for content from before templates and hidden parts.</summary>
    [Fact]
    public async Task AVersionFromBeforeTemplatesIsReadBackExactly()
    {
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        await SaveAsync(owner, 0, Content("cream"));
        const string earlier = """
            {"theme":{"palette":"forest"},"schemaVersion":1,"blocks":[{"type":"hero","text":"หนึ่ง\nสอง <3",
            "schemaVersion":1,"heading":"กาแฟ \"ดอย\" \\ 😀","id":"0198a000-0000-7000-8000-000000000001"}]}
            """;
        await DatabaseFixture.ExecuteAsync(Database.Migrator, $"""
            UPDATE content.storefront_versions SET content = '{earlier}',
                content_hash = '9825d0955d4c416087afc0f5848e8b04acef5aca55a7303cf788a9a7af86148f'
            """);

        AssertContent(JsonNode.Parse(earlier)!.AsObject(), await owner.GetAsync(Path));
    }

    /// <summary>US-021-AC03 and US-022-AC02. The unit tests cover the other rules.</summary>
    [Fact]
    public async Task ARefusedSaveNamesTheFieldAndChangesNothing()
    {
        await using var api = Api();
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
        await using var api = Api();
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

    /// <summary>TF-11-TC04. Neither a later save nor the login of the API changes a version.</summary>
    [Fact]
    public async Task ARecordedVersionStaysExact()
    {
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        await SaveAsync(owner, 0, Content("forest", Hero("ก่อน")));
        var before = await QueryAsync(First);
        await SaveAsync(owner, 1, Content("stone"));

        Assert.Equal(before, await QueryAsync(First));
        foreach (var sql in (string[])["UPDATE content.storefront_versions SET content = '{}'", "DELETE FROM content.storefront_versions"])
        {
            var refused = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(Database.App, sql));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, refused.SqlState);
        }
    }

    /// <summary>TF-11-TC14.</summary>
    [Fact]
    public async Task TheEarlierRoutesKeepTheirShapeAndNeverDropWhatTheyCannotDescribe()
    {
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        var content = Content("forest", Hero("หัวข้อ"));
        using (var saved = await owner.PutAsync(Earlier, new { version = 0, saveId = Guid.CreateVersion7(), content }))
            AssertContent(content, await saved.ExpectAsync(HttpStatusCode.OK));
        var read = await owner.GetAsync(Earlier);
        AssertContent(content, read);
        Assert.Equal(["acknowledgedVersion", "content", "palettes", "publicationStatus", "version"],
            read.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        using (var unknown = await owner.PutAsync(Earlier, new { version = 1, saveId = Guid.CreateVersion7(), content = Templated("story") }))
            await unknown.ExpectAsync(HttpStatusCode.BadRequest);

        var hidden = Announcement("ซ่อน");
        hidden["hidden"] = true;
        foreach (var (version, newer) in new[] { (1, Templated("story", Hero("x"))), (2, Content("cream", Hero("x"), hidden)) })
        {
            await SaveAsync(owner, version, newer);
            await owner.RawGetAsync(Earlier).ExpectAsync(HttpStatusCode.Conflict, "storefront_format_newer");
            await owner.PutAsync(Earlier, new { version = version + 1, saveId = Guid.CreateVersion7(), content })
                .ExpectAsync(HttpStatusCode.Conflict, "storefront_format_newer");
            AssertContent(newer, await owner.GetAsync(Path));
        }

        var preview = await owner.GetAsync($"{Earlier}/preview");
        Assert.Equal("hero", Assert.Single(preview.GetProperty("blocks").EnumerateArray()).Text("type"));
        Assert.False(preview.GetProperty("theme").TryGetProperty("template", out _));
    }

    /// <summary>The database could not store it.</summary>
    [Theory]
    [InlineData("\\ud800")]
    [InlineData("\\u0000")]
    public async Task TextThatIsNotValidUnicodeIsRefused(string text)
    {
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        var body = new JsonObject { ["version"] = 0, ["saveId"] = Guid.CreateVersion7(), ["content"] = Content("cream", Hero("marker")) };
        // Sent as it is, because no serializer writes half of a surrogate pair.
        using var json = new StringContent(body.ToJsonString().Replace("marker", text, StringComparison.Ordinal),
            Encoding.UTF8, "application/json");

        await owner.PutAsync(Path, json).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(0, Version(await owner.GetAsync(Path)));
    }

    /// <summary>US-021-AC05.</summary>
    [Fact]
    public async Task OnlyAnApprovedBrandAndPeopleWithTheRightReachTheirOwnStorefront()
    {
        await using var api = Api();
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
        await using var api = Api();
        var (_, _, owner) = await SellerAsync(api);
        await SaveAsync(owner, 0, Content("forest", Hero("marker-heading")));
        // The API's own login may not change a recorded version.
        await DatabaseFixture.ExecuteAsync(Database.Migrator, $"UPDATE content.storefront_versions SET content_hash = '{new string('0', 64)}'");

        using var response = await owner.RawGetAsync(Path);

        var problem = await response.ExpectAsync(HttpStatusCode.ServiceUnavailable);
        Assert.Equal("storefront_content_invalid", problem.Text("code"));
        Assert.DoesNotContain("marker", problem.GetRawText(), StringComparison.Ordinal);
    }

    private const string First = "SELECT content::text || content_hash FROM content.storefront_versions WHERE number = 1";

    private AdminApi Api() => Database.ApiWithFiles(_server);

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

    internal static JsonObject Templated(string template, params JsonNode[] blocks)
    {
        var content = Content("cream", blocks);
        content["theme"]!["template"] = template;
        return content;
    }

    /// <summary>A part that nobody has filled in yet.</summary>
    internal static JsonObject Part(string type) =>
        new() { ["id"] = Guid.CreateVersion7(), ["type"] = type, ["schemaVersion"] = 1 };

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
