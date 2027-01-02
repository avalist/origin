using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Content;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontPublicationTests;

namespace Origin.WebApi.IntegrationTests.Engagement;

/// <summary>US-044, US-045 and US-046: what a consumer saves and follows, and who may ever learn of it.</summary>
public sealed class SavedTests(DatabaseFixture server) : ConsumerTest(server)
{
    private readonly DatabaseFixture _server = server;

    private protected override void Configure(IWebHostBuilder builder)
    {
        foreach (var (key, value) in _server.FileSettings)
            builder.UseSetting(key, value);
    }

    /// <summary>US-044-AC01, US-045-AC01.</summary>
    [Fact]
    public async Task SavingTwiceIsOneFavoriteAndOneCount()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        Assert.Equal((false, false), await StateAsync(browser, shop));

        foreach (var path in (string[])[shop.Favorite, shop.Follow])
        {
            await Task.WhenAll(Enumerable.Range(0, 2).Select(_ => SaveAsync(browser, path)));
            await SaveAsync(browser, path);
        }

        Assert.Equal((true, true), await StateAsync(browser, shop));
        Assert.Equal((1, 1), (Total(await browser.GetAsync("favorites")), Total(await browser.GetAsync("follows"))));

        // The second time nothing is left to remove.
        foreach (var path in (string[])[shop.Favorite, shop.Favorite, shop.Follow, shop.Follow])
            await RemoveAsync(browser, path);
        Assert.Equal((false, false), await StateAsync(browser, shop));

        // Saving again after removing is a new addition, which also shows that the earlier counts were saved.
        await SaveAsync(browser, shop.Favorite);
        await UntilAsync("SELECT 'saved' FROM reporting.daily_counts HAVING sum(count) >= 3");
        Assert.Equal([$"{shop.Brand} {Guid.Empty} follow_added 1", $"{shop.Brand} {shop.Product} favorite_added 2"],
            await QueryAsync("SELECT concat_ws(' ', brand_id, product_id, type, sum(count)) FROM reporting.daily_counts GROUP BY brand_id, product_id, type ORDER BY type DESC"));
    }

    /// <summary>US-044-AC03, US-045-AC03.</summary>
    [Fact]
    public async Task OnlyWhatIsShownCanBeAddedAndOnlyWhileAccountsAreAllowed()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        var action = await Operator.EnforceAsync(shop.Brand, "restriction", "brand");
        var unknown = Guid.NewGuid();
        foreach (var path in (string[])[shop.Favorite, shop.Follow, $"favorites/{unknown}", $"follows/{unknown}"])
            await RefusedAsync(browser, path, HttpStatusCode.NotFound, "page_unknown");
        Assert.Equal((false, false), await StateAsync(browser, shop));
        await Operator.LiftAsync(shop.Brand, action).ExpectAsync(HttpStatusCode.NoContent);

        await SaveAsync(browser, shop.Favorite);
        await SaveAsync(browser, shop.Follow);
        await Operator.PauseAsync("consumer_accounts");

        var (_, _, other) = await AddProductAsync(shop);
        foreach (var path in (string[])[other, shop.Follow])
            await RefusedAsync(browser, path, HttpStatusCode.Forbidden, "activity_unavailable");
        Assert.Equal((1, 1), (Total(await browser.GetAsync("favorites")), Total(await browser.GetAsync("follows"))));
        await RemoveAsync(browser, shop.Favorite);
        await RemoveAsync(browser, shop.Follow);
        Assert.Equal((false, false), await StateAsync(browser, shop));
    }

    /// <summary>US-046-AC01 and AC02: one condition ends at a time.</summary>
    [Fact]
    public async Task TheListsShowDetailsExactlyWhileTheyAreShown()
    {
        var shop = await SellAsync();
        await SaveStorefrontAsync(shop.Owner);
        var (first, _, later) = await AddProductAsync(shop);
        var browser = await SignedInAsync(Email);
        var savedAt = Api.Clock.GetUtcNow();
        await SaveAsync(browser, shop.Favorite);
        await SaveAsync(browser, shop.Follow);
        Api.Clock.Advance(TimeSpan.FromMinutes(1));
        await SaveAsync(browser, later);

        var page = await browser.GetAsync("favorites");
        Assert.Equal([first, shop.Product], page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("productId").GetGuid()));
        var card = page.GetProperty("items")[1].GetProperty("card");
        Assert.Equal((shop.Product, shop.Brand, "120.50", "available"), (card.GetProperty("id").GetGuid(),
            card.GetProperty("brandId").GetGuid(), card.Text("lowestPriceThb"), card.Text("availability")));
        await RemoveAsync(browser, later);
        await ShownAsync(product: true, brand: true);

        await Operator.PauseAsync("public_publishing", shop.Brand);
        await ShownAsync(product: false, brand: false);
        await Operator.ReopenAsync("public_publishing", 1, shop.Brand);
        await ShownAsync(product: true, brand: true);

        foreach (var (target, id) in new (string, Guid?)[] { ("brand", null), ("product", shop.Product), ("storefront", null) })
        {
            var action = await Operator.EnforceAsync(shop.Brand, "restriction", target, id);
            await ShownAsync(product: target == "storefront", brand: target != "brand", hasPage: target != "storefront");
            await Operator.LiftAsync(shop.Brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await ShownAsync(product: true, brand: true);
        }

        // An inactive brand can still be followed, but its products are hidden.
        foreach (var (end, restore, brand) in new[]
                 {
                     ("UPDATE seller.brands SET last_active_on = last_active_on - 91", "UPDATE seller.brands SET last_active_on = last_active_on + 91", true),
                     ("UPDATE seller.approvals SET ended_at = now(), ended_by = approved_by", "UPDATE seller.approvals SET ended_at = NULL, ended_by = NULL", false)
                 })
        {
            await DatabaseFixture.ExecuteAsync(Database.Migrator, end);
            await ShownAsync(product: false, brand);
            await DatabaseFixture.ExecuteAsync(Database.Migrator, restore);
            await ShownAsync(product: true, brand: true);
        }

        await shop.Owner.PostAsync($"products/{shop.Product}/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await ShownAsync(product: false, brand: true);
        // What is hidden can be removed.
        await RemoveAsync(browser, shop.Favorite);
        Assert.Equal(0, Total(await browser.GetAsync("favorites")));

        async Task ShownAsync(bool product, bool brand, bool hasPage = true)
        {
            var favorite = Assert.Single((await browser.GetAsync("favorites")).GetProperty("items").EnumerateArray());
            Assert.Equal(savedAt, favorite.GetProperty("savedAt").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
            Assert.Equal(product ? JsonValueKind.Object : JsonValueKind.Null, favorite.GetProperty("card").ValueKind);
            var follow = Assert.Single((await browser.GetAsync("follows")).GetProperty("items").EnumerateArray());
            Assert.Equal(savedAt, follow.GetProperty("followedAt").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));
            Assert.Equal(brand ? JsonValueKind.Object : JsonValueKind.Null, follow.GetProperty("brand").ValueKind);
            if (brand)
            {
                Assert.Equal(($"shop-{shop.Brand:N}", hasPage),
                    (follow.GetProperty("brand").Text("slug"), follow.GetProperty("brand").GetProperty("hasPage").GetBoolean()));
            }
        }
    }

    /// <summary>§3: 500 favorites, 24 on a page, and 200 follows, 12 on a page.</summary>
    [Fact]
    public async Task AFullListTakesNothingNewAndHasPages()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        var id = await IdAsync(Email);
        await ExecuteAsync($"""
            INSERT INTO engagement.favorites (consumer_id, product_id, brand_id, created_at)
                SELECT '{id}', gen_random_uuid(), gen_random_uuid(), now() - n * interval '1 day' FROM generate_series(1, 500) AS n;
            INSERT INTO engagement.follows (consumer_id, brand_id, created_at)
                SELECT '{id}', gen_random_uuid(), now() - n * interval '1 day' FROM generate_series(1, 200) AS n
            """);

        foreach (var (list, path, total, pages, onLast) in new[] { ("favorites", shop.Favorite, 500, 21, 20), ("follows", shop.Follow, 200, 17, 8) })
        {
            await RefusedAsync(browser, path, HttpStatusCode.Conflict, "saved_limit");
            var last = await browser.GetAsync($"{list}?page={pages}");
            Assert.Equal((total, pages, onLast), (Total(last), last.GetProperty("pageCount").GetInt32(), last.GetProperty("items").GetArrayLength()));

            var oldest = last.GetProperty("items")[onLast - 1].GetProperty(list == "favorites" ? "productId" : "brandId").GetGuid();
            await RemoveAsync(browser, $"{list}/{oldest}");
            await SaveAsync(browser, path);
            // It is full again, and this one is already in it.
            await SaveAsync(browser, path);
            Assert.Equal(total, Total(await browser.GetAsync(list)));

            using var refused = await browser.RawGetAsync($"{list}?page=0");
            Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
            Assert.Contains("page_invalid", await refused.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        }
    }

    /// <summary>US-044-AC04, US-045-AC02.</summary>
    [Fact]
    public async Task OnlyTheConsumerSeesItAndNothingIsLeftAfterTheAccount()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        var other = await SignedInAsync($"other-{Run}@example.test");
        foreach (var path in (string[])[shop.Favorite, shop.Follow])
            await SaveAsync(browser, path);
        Assert.Equal((false, false), await StateAsync(other, shop));
        Assert.Equal((0, 0), (Total(await other.GetAsync("favorites")), Total(await other.GetAsync("follows"))));
        foreach (var path in (string[])[shop.Favorite, shop.Follow])
        {
            await RemoveAsync(other, path);
            await SaveAsync(other, path);
        }

        Assert.Equal((true, true), await StateAsync(browser, shop));
        await UntilAsync("SELECT 'saved' FROM reporting.daily_counts HAVING sum(count) = 4");
        var id = await IdAsync(Email);
        Assert.Equal(["engagement.favorites", "engagement.follows", "reporting.pairs"], await OutsideIdentityAsync(id));

        Assert.Null(await browser.DeleteAccountAsync());
        await ExecuteAsync("UPDATE identity.outbox_messages SET next_attempt_at = now() WHERE type = 'identity.consumer_deleted.v1'");
        await RunWorkerAsync();

        Assert.Empty(await OutsideIdentityAsync(id));
        Assert.Equal((true, true), await StateAsync(other, shop));
        Assert.Equal("4", await ScalarAsync("SELECT sum(count)::text FROM reporting.daily_counts"));
        Assert.DoesNotContain(id, string.Join('\n', ApiLogs), StringComparison.OrdinalIgnoreCase);
    }

    private sealed record Shop(Guid Brand, Guid Product, AdminBrowser Owner)
    {
        public string Favorite => $"favorites/{Product}";
        public string Follow => $"follows/{Brand}";
    }

    private async Task<Shop> SellAsync()
    {
        await Operator.ApproveAsync("visitor_events");
        await Operator.ApproveAsync("public_publishing");
        var (brand, _, owner) = await Api.ApprovedSellerAsync(Database, Operator, $"owner-{Run}@example.test");
        var (product, _) = await owner.PassedProductAsync(Operator, brand);
        return new Shop(brand, IdOf(product), owner);
    }

    /// <summary>Another product of a brand that is trusted by now.</summary>
    private static async Task<(Guid Id, CompleteProduct Product, string Favorite)> AddProductAsync(Shop shop)
    {
        var product = await shop.Owner.CompleteProductAsync();
        await shop.Owner.PublishListingAsync(product);
        return (IdOf(product), product, $"favorites/{IdOf(product)}");
    }

    private async Task SaveStorefrontAsync(AdminBrowser owner)
    {
        await StorefrontTests.SaveAsync(owner, 0, StorefrontTests.Content("cream", Announcement()));
        await RequestAsync(owner, 1);
        await using var worker = BuildWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'done' FROM content.publications WHERE status = 'acknowledged'");
        await worker.StopAsync(CancellationToken);
    }

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private Task<string> IdAsync(string email) => ScalarAsync($"SELECT id::text FROM identity.consumers WHERE email = '{email}'");

    private async Task<IEnumerable<string>> OutsideIdentityAsync(string id) =>
        (await TablesWithAsync(id)).Where(table => !table.StartsWith("identity.", StringComparison.Ordinal));

    private static int Total(JsonElement page) => page.GetProperty("total").GetInt32();

    private static async Task<(bool Follows, bool IsFavorite)> StateAsync(ConsumerBrowser browser, Shop shop)
    {
        var state = await browser.GetAsync($"saved/state?brandId={shop.Brand}&productId={shop.Product}");
        return (state.GetProperty("follows").GetBoolean(), state.GetProperty("isFavorite").GetBoolean());
    }

    private static Task SaveAsync(ConsumerBrowser browser, string path) =>
        browser.PutAsync(path).ExpectAsync(HttpStatusCode.NoContent);

    private static Task RemoveAsync(ConsumerBrowser browser, string path) =>
        browser.DeleteAsync(path).ExpectAsync(HttpStatusCode.NoContent);

    private static Task RefusedAsync(ConsumerBrowser browser, string path, HttpStatusCode expected, string code) =>
        browser.PutAsync(path).ExpectAsync(expected, code);
}
