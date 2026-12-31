using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>Products and channels in a storefront, and its preview, through the API.</summary>
public sealed class StorefrontReferenceTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the brand";
    private const string Preview = "storefront/draft/preview";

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
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-022-AC01, and the headers of US-021-AC06.</summary>
    [Fact]
    public async Task ThePreviewShowsTheBlocksInOrderWithCurrentFacts()
    {
        var (product, revision) = await _owner.PassedProductAsync(_operator, _brand);
        var channel = await _owner.VerifiedChannelAsync(_operator, _brand);
        var offered = Assert.Single((await _owner.GetAsync("storefront/products")).EnumerateArray());
        Assert.Equal((IdOf(product), revision, "ชาตัวอย่าง", "tea", true), (offered.GetProperty("id").GetGuid(),
            offered.GetProperty("revisionId").GetGuid(), offered.Text("title"), offered.Text("category"),
            offered.GetProperty("hasCover").GetBoolean()));
        Assert.NotEmpty(offered.Text("primaryTaste")!);
        Assert.Equal(channel, Assert.Single((await _owner.GetAsync("storefront/channels")).EnumerateArray()).GetProperty("id").GetGuid());
        using (var cover = await _owner.RawGetAsync($"storefront/products/{IdOf(product)}/cover"))
        {
            Assert.Equal(ImageTests.Png, await cover.Content.ReadAsByteArrayAsync(CancellationToken));
            Assert.True(cover.Headers.CacheControl?.NoStore);
            Assert.Equal("nosniff", Assert.Single(cover.Headers.GetValues("X-Content-Type-Options")));
        }

        var (products, contact) = (Products(IdOf(product)), Contact(channel));
        await SaveAsync(_owner, 0, StorefrontTests.Content("forest", products, contact));
        await SaveAsync(_owner, 1, StorefrontTests.Content("forest", contact, products));

        using var response = await _owner.RawGetAsync(Preview);
        var preview = await response.ExpectAsync(HttpStatusCode.OK);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("noindex", Assert.Single(response.Headers.GetValues("X-Robots-Tag")));
        Assert.Equal((2, "Synthetic Coffee", "forest"), (preview.GetProperty("version").GetInt32(),
            preview.Text("publicName"), preview.GetProperty("theme").Text("palette")));
        var blocks = preview.GetProperty("blocks");
        Assert.Equal(["contact", "products"], blocks.EnumerateArray().Select(block => block.Text("type")));
        Assert.Equal(Verifications.ChannelAddress, Assert.Single(blocks[0].GetProperty("channels").EnumerateArray()).Text("address"));
        Assert.True(JsonElement.DeepEquals(offered, Assert.Single(blocks[1].GetProperty("products").EnumerateArray())));
        Assert.Empty(preview.GetProperty("omitted").EnumerateArray());
    }

    /// <summary>US-022-AC04.</summary>
    [Fact]
    public async Task WhatStopsQualifyingStaysInTheDraftUntilItIsRemoved()
    {
        var (product, revision) = await _owner.PassedProductAsync(_operator, _brand);
        var channel = await _owner.VerifiedChannelAsync(_operator, _brand);
        var (products, contact) = (Products(IdOf(product)), Contact(channel));
        await SaveAsync(_owner, 0, StorefrontTests.Content("cream", products, contact));

        await ReviewAsync(product, revision, version: 2);
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/channels/{channel}/withdraw", new { reason = Reason });

        var preview = await _owner.GetAsync(Preview);
        Assert.Empty(preview.GetProperty("blocks")[0].GetProperty("products").EnumerateArray());
        Assert.Empty(preview.GetProperty("blocks")[1].GetProperty("channels").EnumerateArray());
        Assert.Equal(
            [
                (products["id"]!.GetValue<Guid>(), "product", IdOf(product)),
                (contact["id"]!.GetValue<Guid>(), "channel", channel)
            ],
            preview.GetProperty("omitted").EnumerateArray().Select(item =>
                (item.GetProperty("blockId").GetGuid(), item.Text("kind")!, item.GetProperty("id").GetGuid())));
        Assert.Empty((await _owner.GetAsync("storefront/products")).EnumerateArray());
        await _owner.RawGetAsync($"storefront/products/{IdOf(product)}/cover").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");

        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await _owner.PostAsync(StorefrontPublicationTests.Publications, new { version = 1 })
            .ExpectAsync(HttpStatusCode.Conflict, "storefront_reference_invalid");

        // A hidden part shows nothing, so what it holds does not matter to customers.
        var (hiddenProducts, hiddenContact) = (products.DeepClone(), contact.DeepClone());
        hiddenProducts["hidden"] = true;
        hiddenContact["hidden"] = true;
        await SaveAsync(_owner, 1, StorefrontTests.Content("cream",
            StorefrontPublicationTests.Announcement(), hiddenProducts, hiddenContact, Part("story")));
        var hidden = await _owner.GetAsync(Preview);
        Assert.Equal("announcement", Assert.Single(hidden.GetProperty("blocks").EnumerateArray()).Text("type"));
        Assert.Empty(hidden.GetProperty("omitted").EnumerateArray());
        await SaveAsync(_owner, 2, StorefrontTests.Content("cream",
            StorefrontPublicationTests.Announcement(), hiddenProducts, hiddenContact));
        await StorefrontPublicationTests.RequestAsync(_owner, 3);

        // Both may move within the draft. Once a save leaves them out, they cannot come back.
        var saved = await SaveAsync(_owner, 3, StorefrontTests.Content("stone", contact, products));
        Assert.Equal(2, saved.GetProperty("content").GetProperty("blocks").GetArrayLength());
        await SaveAsync(_owner, 4, StorefrontTests.Content("stone"));
        await RefusedAsync(products, "blocks[0].productIds[0]", "product_not_available", version: 5);
        await RefusedAsync(contact, "blocks[0].channelIds[0]", "channel_not_available", version: 5);
    }

    /// <summary>US-022-AC03, for products and channels.</summary>
    [Fact]
    public async Task ForeignUnknownAndUnpublishedReferencesGetTheSameAnswer()
    {
        var (otherBrand, _, stranger) = await _api.ApprovedSellerAsync(Database, _operator, "stranger@example.test");
        var (foreign, _) = await stranger.PassedProductAsync(_operator, otherBrand);
        var foreignChannel = await stranger.VerifiedChannelAsync(_operator, otherBrand);
        var waiting = await _owner.CompleteProductAsync();
        await _owner.PublishListingAsync(waiting);
        var unverified = (await _owner.ExpectAsync(HttpStatusCode.OK, "channels",
            new { type = "website", address = "https://unverified.example.com/" })).GetProperty("id").GetGuid();

        foreach (var product in (Guid[])[IdOf(foreign), IdOf(waiting), Guid.CreateVersion7()])
        {
            await RefusedAsync(Products(product), "blocks[0].productIds[0]", "product_not_available");
            await _owner.RawGetAsync($"storefront/products/{product}/cover").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        }

        foreach (var channel in (Guid[])[foreignChannel, unverified, Guid.CreateVersion7()])
            await RefusedAsync(Contact(channel), "blocks[0].channelIds[0]", "channel_not_available");

        Assert.Empty((await _owner.GetAsync("storefront/products")).EnumerateArray());
        Assert.Empty((await _owner.GetAsync("storefront/channels")).EnumerateArray());
        Assert.Equal(0, (await _owner.GetAsync("storefront")).GetProperty("version").GetInt32());
    }

    /// <summary>US-051-AC03, US-052-AC03 and US-053-AC04 of R1-FS07, as a storefront sees them.</summary>
    [Fact]
    public async Task OnlyThePublishedVersionDescribesTheProduct()
    {
        var (product, first) = await _owner.PassedProductAsync(_operator, _brand);
        await _owner.PutAsync(product.Path, product.Edit with { Title = "ชื่อใหม่" }).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal([(first, "ชาตัวอย่าง")], await OfferedAsync());
        var second = await _owner.PublishListingAsync(product with { Edit = product.Edit with { Version = product.Version + 1 } });
        Assert.Equal([(second, "ชื่อใหม่")], await OfferedAsync());
        Assert.Empty((await _owner.GetAsync("storefront/products?offset=1")).EnumerateArray());

        await ReviewAsync(product, second, version: 1);
        Assert.Empty(await OfferedAsync());
        await _operator.DecideListingAsync(Listings.ReviewPath(_brand, product), second, "passed", version: 2)
            .ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([(second, "ชื่อใหม่")], await OfferedAsync());

        // The brand loses the category of the product, and gets it back.
        await SetCategoryAsync("tea", "matcha");
        Assert.Empty(await OfferedAsync());
        await SetCategoryAsync("matcha", "tea");
        Assert.Equal([(second, "ชื่อใหม่")], await OfferedAsync());

        async Task<IEnumerable<(Guid, string?)>> OfferedAsync() =>
            (await _owner.GetAsync("storefront/products")).EnumerateArray()
                .Select(row => (row.GetProperty("revisionId").GetGuid(), row.Text("title")));
    }

    /// <summary>US-021-AC06.</summary>
    [Fact]
    public async Task TheNextPreviewShowsNothingOnceAccessEnds()
    {
        await SaveAsync(_owner, 0, StorefrontTests.Content("forest"));
        var editor = await EditorAsync("editor@example.test");
        var leaver = await EditorAsync("leaver@example.test");
        foreach (var browser in (AdminBrowser[])[editor, leaver, _owner])
            Assert.Equal(HttpStatusCode.OK, await browser.StatusAsync(Preview));

        await DatabaseFixture.ExecuteAsync(Database.App, """
            DELETE FROM seller.membership_rights WHERE membership_id IN (
                SELECT m.id FROM seller.memberships m JOIN identity.users u ON u.id = m.account_id WHERE u.email = 'editor@example.test')
            """);
        await DatabaseFixture.ExecuteAsync(Database.App, """
            UPDATE seller.memberships SET ended_at = now()
            WHERE account_id = (SELECT id FROM identity.users WHERE email = 'leaver@example.test')
            """);
        await _owner.PostAsync("auth/sign-out", new { }).ExpectAsync(HttpStatusCode.NoContent);

        foreach (var (browser, status) in new[]
                 {
                     (editor, HttpStatusCode.Forbidden), (leaver, HttpStatusCode.Forbidden), (_owner, HttpStatusCode.Unauthorized)
                 })
        {
            using var response = await browser.RawGetAsync(Preview);
            Assert.DoesNotContain("forest", (await response.ExpectAsync(status)).GetRawText(), StringComparison.Ordinal);
            Assert.True(response.Headers.CacheControl?.NoStore);
        }
    }

    private async Task<AdminBrowser> EditorAsync(string email)
    {
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", BrandRights.StorefrontManage);
        return await _api.SignedInAsync(account);
    }

    private Task ReviewAsync(CompleteProduct product, Guid revision, int version) => _operator
        .ReviewListingAsync(Listings.ReviewPath(_brand, product), revision, version, Reason).ExpectAsync(HttpStatusCode.NoContent);

    private Task SetCategoryAsync(string from, string to) => DatabaseFixture.ExecuteAsync(Database.App,
        $"UPDATE seller.submissions SET categories = array_replace(categories, '{from}', '{to}') WHERE brand_id = '{_brand}'");

    private async Task RefusedAsync(JsonObject block, string field, string code, int version = 0)
    {
        using var response = await PutAsync(_owner, version, StorefrontTests.Content("cream", block));
        var problem = await response.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(code, problem.GetProperty("errors").GetProperty(field)[0].Text("code"));
    }

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private static JsonObject Products(Guid product) => new()
    {
        ["id"] = Guid.CreateVersion7(), ["type"] = "products", ["schemaVersion"] = 1, ["productIds"] = new JsonArray(product)
    };

    private static JsonObject Contact(Guid channel) => new()
    {
        ["id"] = Guid.CreateVersion7(), ["type"] = "contact", ["schemaVersion"] = 1, ["channelIds"] = new JsonArray(channel)
    };
}
