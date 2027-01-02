using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Engagement;

/// <summary>US-059: what a consumer reads about the brands they follow.</summary>
public sealed class FeedTests(DatabaseFixture server) : EngagementTest(server)
{
    /// <summary>US-059-AC01 and AC02. A restock and an update share each moment, also where the first page ends.</summary>
    [Fact]
    public async Task TheLast90DaysOfFollowedBrandsAreListedNewestFirst()
    {
        var shop = await SellAsync();
        var other = await AddShopAsync("other");
        var browser = await SignedInAsync(Email);
        await SaveAsync(browser, shop.Follow);
        await ReleasedAsync(shop, daysAgo: 89);
        // The last one of each is too old.
        await ChangeRowsAsync($"""
            INSERT INTO catalogue.restocks (id, brand_id, product_id, occurred_at)
                SELECT gen_random_uuid(), '{shop.Brand}', '{shop.Product}', now() - n * interval '1 day'
                FROM unnest(ARRAY[1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,91]) AS n;
            INSERT INTO engagement.updates (id, brand_id, text, published_by, published_at, version)
                SELECT gen_random_uuid(), '{shop.Brand}', n::text, gen_random_uuid(), now() - n * interval '1 day', 1
                FROM unnest(ARRAY[1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,91]) AS n
            """);

        var first = await browser.GetAsync("feed");
        var second = await browser.GetAsync($"feed?before={first.Text("next")}");
        JsonElement[] all = [.. Items(first), .. Items(second)];

        Assert.Equal((20, 11, null), (Items(first).Count, Items(second).Count, second.Text("next")));
        Assert.Equal(31, all.Select(item => item.GetProperty("id").GetGuid()).Distinct().Count());
        Assert.Equal([("release", 1), ("restock", 15), ("update", 15)],
            all.CountBy(item => item.Text("kind")!).Select(kind => (kind.Key, kind.Value)).Order());
        var dates = all.Select(item => item.GetProperty("occurredAt").GetDateTimeOffset()).ToList();
        Assert.Equal(dates.OrderDescending(), dates);
        Assert.Equal(("release", shop.Product), (all[^1].Text("kind"), all[^1].GetProperty("id").GetGuid()));

        await SaveAsync(browser, other.Follow);
        Assert.Equal(other.Product, Items(await browser.GetAsync("feed"))[0].GetProperty("id").GetGuid());
        await RemoveAsync(browser, shop.Follow);
        Assert.Equal(other.Product, Assert.Single(await FeedAsync(browser)).GetProperty("id").GetGuid());

        using var refused = await browser.RawGetAsync("feed?before=x");
        Assert.Contains("cursor_invalid", (await refused.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);
    }

    /// <summary>US-059-AC03, US-058-AC01 and AC02.</summary>
    [Fact]
    public async Task AnEntryKeepsItsDateAndShowsTheFactsOfNow()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        await SaveAsync(browser, shop.Follow);
        await ReleasedAsync(shop, daysAgo: 30);
        await RestockedAsync(shop, daysAgo: 2);
        var update = await WriteAsync(shop, "ล็อตใหม่\nมาแล้ว");
        var before = await FeedAsync(browser);
        Assert.Equal(["update", "restock", "release"], before.Select(item => item.Text("kind")));
        Assert.Equal(("ล็อตใหม่\nมาแล้ว", false, $"shop-{shop.Brand:N}"),
            (before[0].Text("text"), before[0].GetProperty("isEdited").GetBoolean(), before[0].Text("slug")));
        Assert.Equal(before[1].Text("brandName"), before[0].Text("brandName"));

        Api.Clock.Advance(TimeSpan.FromMinutes(1));
        await SellOutAsync(shop);
        await shop.Owner.PutAsync($"updates/{update}", new { version = 1, text = "แก้ไขแล้ว", productId = shop.Product })
            .ExpectAsync(HttpStatusCode.OK);

        var after = await FeedAsync(browser);
        Assert.Equal(before.Select(Place), after.Select(Place));
        Assert.All(after, item => Assert.Equal((shop.Product, "sold_out", null), (item.GetProperty("card").GetProperty("id").GetGuid(),
            item.GetProperty("card").Text("availability"), item.GetProperty("card").Text("lowestPriceThb"))));
        Assert.Equal(("แก้ไขแล้ว", true), (after[0].Text("text"), after[0].GetProperty("isEdited").GetBoolean()));
        Assert.All(after.Skip(1), item => Assert.Null(item.Text("text")));

        await shop.Owner.DeleteAsync($"updates/{update}").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(["restock", "release"], await KindsAsync(browser));
    }

    /// <summary>US-059-AC04 and US-058-AC04: one condition ends at a time, and everything returns to its place.</summary>
    [Fact]
    public async Task WhatIsHiddenIsGoneAtTheNextRequest()
    {
        var shop = await SellAsync();
        var browser = await SignedInAsync(Email);
        await SaveAsync(browser, shop.Follow);
        await ReleasedAsync(shop, daysAgo: 30);
        await RestockedAsync(shop, daysAgo: 2);
        var update = await WriteAsync(shop, "ข่าว");
        var all = (await FeedAsync(browser)).Select(Place).ToList();
        Assert.Equal(3, all.Count);

        await Operator.PauseAsync("public_publishing", shop.Brand);
        Assert.Empty(await KindsAsync(browser));
        await Operator.ReopenAsync("public_publishing", 1, shop.Brand);
        await BackAsync();

        foreach (var (target, id, left) in new (string, Guid?, string[])[]
                 {
                     ("brand", null, []), ("product", shop.Product, ["update"]), ("update", update, ["restock", "release"])
                 })
        {
            var action = await Operator.EnforceAsync(shop.Brand, "restriction", target,
                target == "update" ? null : id, target == "update" ? id : null);
            var shown = await FeedAsync(browser);
            Assert.Equal(left, shown.Select(item => item.Text("kind")));
            // The update stays as text only.
            if (target == "product")
                Assert.Equal(("ข่าว", JsonValueKind.Null), (shown[0].Text("text"), shown[0].GetProperty("card").ValueKind));
            await Operator.LiftAsync(shop.Brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await BackAsync();
        }

        await ChangeRowsAsync("UPDATE seller.brands SET last_active_on = last_active_on - 91");
        Assert.Empty(await KindsAsync(browser));
        await ChangeRowsAsync("UPDATE seller.brands SET last_active_on = last_active_on + 91");
        await BackAsync();

        await shop.Owner.PostAsync($"products/{shop.Product}/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(["update"], await KindsAsync(browser));

        async Task BackAsync() => Assert.Equal(all, (await FeedAsync(browser)).Select(Place));
    }

    /// <summary>US-059-AC05.</summary>
    [Fact]
    public async Task AnEmptyFeedSaysWhetherTheConsumerFollowsAnybody()
    {
        var shop = await SellAsync();
        await ReleasedAsync(shop, daysAgo: 91);
        var browser = await SignedInAsync(Email);

        Assert.Equal((0, false), await EmptyAsync());
        await SaveAsync(browser, shop.Follow);
        Assert.Equal((0, true), await EmptyAsync());

        async Task<(int, bool)> EmptyAsync()
        {
            var feed = await browser.GetAsync("feed");
            return (Items(feed).Count, feed.GetProperty("followsAny").GetBoolean());
        }
    }

    private static List<JsonElement> Items(JsonElement feed) => [.. feed.GetProperty("items").EnumerateArray()];

    private static async Task<List<JsonElement>> FeedAsync(ConsumerBrowser browser) => Items(await browser.GetAsync("feed"));

    private static async Task<IEnumerable<string?>> KindsAsync(ConsumerBrowser browser) =>
        (await FeedAsync(browser)).Select(item => item.Text("kind"));

    private static (Guid Id, string? OccurredAt) Place(JsonElement item) =>
        (item.GetProperty("id").GetGuid(), item.Text("occurredAt"));

    private static async Task<Guid> WriteAsync(Shop shop, string text) =>
        (await shop.Owner.ExpectAsync(HttpStatusCode.Created, "updates", new { text, productId = shop.Product }))
            .GetProperty("id").GetGuid();

    private static async Task SellOutAsync(Shop shop)
    {
        var path = $"products/{shop.Product}";
        var draft = await shop.Owner.GetAsync(path);
        var revision = draft.GetProperty("review").GetProperty("id").GetGuid();
        var pack = draft.GetProperty("variants")[0].GetProperty("id").GetGuid();
        await shop.Owner.PutAsync($"{path}/revisions/{revision}/offers", new
        {
            offersVersion = 1, variants = new[] { new { id = pack, priceThb = "120.50", availability = "sold_out" } }
        }).ExpectAsync(HttpStatusCode.OK);
    }

    private Task ReleasedAsync(Shop shop, int daysAgo) => ExecuteAsync(
        $"UPDATE catalogue.products SET first_published_at = now() - interval '{daysAgo} days' WHERE id = '{shop.Product}'");

    private Task RestockedAsync(Shop shop, int daysAgo) => ChangeRowsAsync($"""
        INSERT INTO catalogue.restocks (id, brand_id, product_id, occurred_at)
        VALUES (gen_random_uuid(), '{shop.Brand}', '{shop.Product}', now() - interval '{daysAgo} days')
        """);

    private Task ChangeRowsAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.Migrator, sql);
}
