using System.Globalization;
using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>US-057 and TF-15-TC01: the list of new products of all brands, asked again after every change.</summary>
public sealed class NewReleaseTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the brand";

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

    /// <summary>US-057-AC01, with products of two brands and the live price.</summary>
    [Fact]
    public async Task ProductsOfAllBrandsFromTheLast90DaysAreListedNewestFirst()
    {
        var (first, revision) = await _owner.PassedProductAsync(_operator, _brand);
        var tooOld = await PublishedAsync(_owner);
        var (otherBrand, _, otherOwner) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var (other, _) = await otherOwner.PassedProductAsync(_operator, otherBrand);
        Assert.Empty(await ListedAsync());

        await _operator.ApproveAsync("public_publishing");
        await FirstPublishedAsync(first, daysAgo: 89);
        await FirstPublishedAsync(tooOld, daysAgo: 91);
        await FirstPublishedAsync(other, daysAgo: 1);
        var pack = first.Edit.Variants[0];
        await _owner.PutAsync($"{first.Path}/revisions/{revision}/offers", new
        {
            offersVersion = 1,
            variants = (object[])[new { id = ((JsonElement)pack).GetProperty("id").GetGuid(), priceThb = "99.00", availability = "available" }]
        }).ExpectAsync(HttpStatusCode.OK);

        var page = await PageAsync();

        Assert.Equal((2, 1, 1), (Number(page, "total"), Number(page, "page"), Number(page, "pageCount")));
        Assert.Equal([IdOf(other), IdOf(first)], Ids(page));
        var card = page.GetProperty("items")[1];
        Assert.Equal((_brand, $"shop-{_brand:N}", "99.00", "available", first.ImageId),
            (card.GetProperty("brandId").GetGuid(), card.Text("slug"), card.Text("lowestPriceThb"), card.Text("availability"),
                card.GetProperty("coverImageId").GetGuid()));
        Assert.Empty(Ids(await PageAsync(2)));
        await _api.PublicGetAsync("new-releases?page=501").ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
    }

    /// <summary>US-057-AC02 and AC03.</summary>
    [Fact]
    public async Task TheDateIsTheFirstPublicationAndNeverMoves()
    {
        await _operator.ApproveAsync("public_publishing");
        var product = await _owner.CompleteProductAsync();
        var revision = await _owner.PublishListingAsync(product);
        Assert.Empty(await ListedAsync());

        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var review = Listings.ReviewPath(_brand, product);
        await _operator.DecideListingAsync(review, revision, "passed").ExpectAsync(HttpStatusCode.NoContent);
        var passedAt = _api.Clock.GetUtcNow();
        Assert.Equal(passedAt, await DateAsync(product), TimeSpan.FromMilliseconds(1));

        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await _operator.ReviewListingAsync(review, revision, 2, Reason).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await ListedAsync());
        await _operator.DecideListingAsync(review, revision, "passed", version: 3).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await ListedAsync());
        await _owner.PublishListingAsync(product);
        Assert.Equal(passedAt, await DateAsync(product), TimeSpan.FromMilliseconds(1));

        // The brand is trusted now, so the date of its next product is when it publishes it.
        var direct = await PublishedAsync(_owner);
        Assert.Equal(_api.Clock.GetUtcNow(), await DateAsync(direct), TimeSpan.FromMilliseconds(1));
    }

    /// <summary>TF-15-TC01 and US-057-AC04: one condition ends at a time, for the list and for the product page.</summary>
    [Fact]
    public async Task AProductIsListedExactlyWhileItsPageCanBeOpened()
    {
        var (product, revision) = await _owner.PassedProductAsync(_operator, _brand);
        await ShownAsync(product, false);
        await _operator.ApproveAsync("public_publishing");
        await ShownAsync(product, true);

        await _operator.PauseAsync("public_publishing", _brand);
        await ShownAsync(product, false);
        await _operator.ReopenAsync("public_publishing", 1, _brand);
        await ShownAsync(product, true);
        await _operator.PauseAsync("public_publishing");
        await ShownAsync(product, false);
        await _operator.ReopenAsync("public_publishing", 2);
        await ShownAsync(product, true);

        foreach (var (target, id) in new (string, Guid?)[] { ("product", IdOf(product)), ("brand", null) })
        {
            var action = await _operator.EnforceAsync(_brand, "restriction", target, id);
            await ShownAsync(product, false);
            await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await ShownAsync(product, true);
        }

        // Approved for another category only, inactive, and without a live approval.
        foreach (var (end, restore) in new[]
                 {
                     ("UPDATE seller.submissions SET categories = '{coffee}'", "UPDATE seller.submissions SET categories = '{coffee,tea}'"),
                     ("UPDATE seller.brands SET last_active_on = last_active_on - 91", "UPDATE seller.brands SET last_active_on = last_active_on + 91"),
                     ("UPDATE seller.approvals SET ended_at = now(), ended_by = approved_by", "UPDATE seller.approvals SET ended_at = NULL, ended_by = NULL")
                 })
        {
            await ExecuteAsync(end);
            await ShownAsync(product, false);
            await ExecuteAsync(restore);
            await ShownAsync(product, true);
        }

        // The page stays open for links from elsewhere, but no list names a product that nobody sells any more.
        await ExecuteAsync($"""
            INSERT INTO catalogue.revision_offers (brand_id, product_id, revision_id, variant_id, satang, availability)
            SELECT brand_id, product_id, revision_id, id, satang, 'discontinued' FROM catalogue.revision_variants
            WHERE revision_id = '{revision}'
            """);
        Assert.Empty(await ListedAsync());
        await DiscoveredAsync(product, false);
        Assert.Equal(HttpStatusCode.OK, await ProductPageAsync(product));
    }

    private static async Task<CompleteProduct> PublishedAsync(AdminBrowser owner)
    {
        var product = await owner.CompleteProductAsync();
        await owner.PublishListingAsync(product);
        return product;
    }

    private async Task ShownAsync(CompleteProduct product, bool expected)
    {
        Assert.Equal(expected ? [IdOf(product)] : [], await ListedAsync());
        await DiscoveredAsync(product, expected);
        Assert.Equal(expected ? HttpStatusCode.OK : HttpStatusCode.NotFound, await ProductPageAsync(product));
    }

    /// <summary>US-027-AC03: the product list, its total and every option agree.</summary>
    private async Task DiscoveredAsync(CompleteProduct product, bool expected)
    {
        using var response = await _api.PublicGetAsync("products");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var page = JsonElement.Parse(await response.Content.ReadAsStringAsync(CancellationToken));
        Assert.Equal(expected ? [IdOf(product)] : [], Ids(page));
        Assert.Equal(expected ? 1 : 0, Number(page, "total"));
        var filters = page.GetProperty("filters").EnumerateArray().ToList();
        Assert.Equal(expected ? ["category", "taste", "brand", "available"] : [], filters.Select(filter => filter.Text("field")));
        Assert.All(filters.SelectMany(filter => filter.GetProperty("options").EnumerateArray()),
            option => Assert.Equal(1, Number(option, "count")));
    }

    private async Task<HttpStatusCode> ProductPageAsync(CompleteProduct product)
    {
        using var response = await _api.PublicGetAsync($"shops/shop-{_brand:N}/products/{IdOf(product)}");
        return response.StatusCode;
    }

    private async Task<JsonElement> PageAsync(int page = 1)
    {
        using var response = await _api.PublicGetAsync($"new-releases?page={page}");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return JsonElement.Parse(await response.Content.ReadAsStringAsync(CancellationToken));
    }

    /// <summary>The products of the first page, which has all of them in these tests. The total agrees.</summary>
    private async Task<IReadOnlyList<Guid>> ListedAsync()
    {
        var page = await PageAsync();
        var ids = Ids(page);
        Assert.Equal(ids.Count, Number(page, "total"));
        return ids;
    }

    private async Task<DateTimeOffset> DateAsync(CompleteProduct product) =>
        (await PageAsync()).GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == IdOf(product)).GetProperty("firstPublishedAt").GetDateTimeOffset();

    private Task FirstPublishedAsync(CompleteProduct product, int daysAgo) => ExecuteAsync(string.Create(
        CultureInfo.InvariantCulture,
        $"UPDATE catalogue.products SET first_published_at = '{_api.Clock.GetUtcNow().AddDays(-daysAgo):O}' WHERE id = '{IdOf(product)}'"));

    private static List<Guid> Ids(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];

    private static int Number(JsonElement page, string name) => page.GetProperty(name).GetInt32();

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.Migrator, sql);
}
