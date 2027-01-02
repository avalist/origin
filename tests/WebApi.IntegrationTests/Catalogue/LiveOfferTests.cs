using System.Globalization;
using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Catalogue.Listings;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>US-063: the live price and availability of a published version.</summary>
public sealed class LiveOfferTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private CompleteProduct _product = null!;
    private Guid _revision;
    private Guid _pack;

    private string Version => $"{_product.Path}/revisions/{_revision}";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        (_product, _revision) = await _owner.PassedProductAsync(_operator, _brand);
        _pack = (await _owner.GetAsync(_product.Path)).GetProperty("variants")[0].GetProperty("id").GetGuid();
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-063-AC01, and AC04 for a draft that matches the version.</summary>
    [Fact]
    public async Task AChangeIsLiveAtOnceBesideWhatWasPublished()
    {
        var saved = await SavedAsync(1, "99.5", "sold_out");

        Assert.Equal(2, saved.GetProperty("offersVersion").GetInt32());
        Assert.Equal((_pack.ToString(), "99.50", "sold_out"), Offer(Assert.Single(saved.GetProperty("variants").EnumerateArray())));
        Assert.Equal("2: 120.50 available, live 99.50 sold_out", await LiveAsync());
        Assert.True(JsonElement.DeepEquals(await _owner.GetAsync(Version),
            (await _operator.GetAsync($"{ReviewPath(_brand, _product)}/revisions/{_revision}")).GetProperty("content")));
        Assert.Equal("sold_out", (await _owner.GetAsync("products"))[0].Text("availability"));
        var draft = await _owner.GetAsync(_product.Path);
        Assert.Equal((_pack.ToString(), "99.50", "sold_out"), Offer(draft.GetProperty("variants")[0]));
        Assert.Equal(_product.Version + 1, draft.GetProperty("version").GetInt32());
        Assert.False(draft.GetProperty("canPublish").GetBoolean());

        // Sending the same values again saves nothing.
        var same = await SavedAsync(2, "99.50", "sold_out");
        Assert.True(JsonElement.DeepEquals(saved, same));
        Assert.Equal([$"brand_user listing {_revision} {_brand} {_pack} 120.50 99.50 available sold_out"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_id, changes->'variant'->>'to',
                changes->'price'->>'from', changes->'price'->>'to',
                changes->'availability'->>'from', changes->'availability'->>'to')
            FROM audit.records WHERE action = 'listing.offer_changed'
            """));
    }

    /// <summary>US-063-AC04. The next version starts with the values of the draft, and its own count.</summary>
    [Fact]
    public async Task AWaitingPriceStaysInTheDraftAndGoesLiveWithTheNextVersion()
    {
        await EditDraftAsync(_product.Version, "150.00");
        await ChangeAsync(1, "110", "sold_out").ExpectAsync(HttpStatusCode.OK);

        var draft = await _owner.GetAsync(_product.Path);
        Assert.Equal((_pack.ToString(), "150.00", "sold_out"), Offer(draft.GetProperty("variants")[0]));
        Assert.True(draft.GetProperty("canPublish").GetBoolean());
        // The list shows what is live, not what waits.
        await EditDraftAsync(_product.Version + 2, "150.00", "coming_soon");
        Assert.Equal("sold_out", (await _owner.GetAsync("products"))[0].Text("availability"));
        var previous = _revision;
        _revision = (await _owner.ExpectAsync(HttpStatusCode.Created, _product.Path + "/publish",
            new { version = _product.Version + 3 })).GetProperty("id").GetGuid();

        Assert.Equal("1: 150.00 coming_soon, live 150.00 coming_soon", await LiveAsync());
        await _owner.PutAsync($"{_product.Path}/revisions/{previous}/offers", Body(2, "1", "available"))
            .ExpectAsync(HttpStatusCode.Conflict, "listing_changed");
    }

    /// <summary>US-063-AC02.</summary>
    [Fact]
    public async Task OnlyThePublishedVersionThatThePersonSawChanges()
    {
        var both = await Task.WhenAll(ChangeAsync(1, "110", "available"), ChangeAsync(1, "130", "available"));
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], both.Select(row => row.StatusCode).Order());
        var refused = await both.Single(row => row.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
        Assert.Equal("listing_changed", refused.Text("code"));

        // The new price did not change the version that operators act on.
        await _operator.ReviewListingAsync(ReviewPath(_brand, _product), _revision, 2, "Synthetic reason")
            .ExpectAsync(HttpStatusCode.NoContent);
        await ChangeAsync(2, "1", "available").ExpectAsync(HttpStatusCode.Conflict, "listing_not_published");
        await _owner.PostAsync(_product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await ChangeAsync(2, "1", "available").ExpectAsync(HttpStatusCode.Conflict, "listing_not_published");
        Assert.Equal(["1"], await QueryAsync("SELECT count(*)::text FROM audit.records WHERE action = 'listing.offer_changed'"));
    }

    /// <summary>US-063-AC03, and only the brand's own people with the right.</summary>
    [Fact]
    public async Task NothingElseGetsThrough()
    {
        var before = await LiveAsync();
        var pack = new { id = _pack, priceThb = "1", availability = "available" };
        foreach (var (body, code) in ((object, string?)[])
                 [
                     (new { offersVersion = 1, variants = Array.Empty<object>() }, "offers_invalid"),
                     (new { offersVersion = 1, variants = (object[])[pack, pack] }, "offers_invalid"),
                     (new { offersVersion = 1, variants = (object[])[pack, pack with { id = Guid.NewGuid() }] }, "offers_invalid"),
                     (new { offersVersion = 1, variants = (object[])[new { id = _pack, priceThb = "1", availability = "available", grams = 1 }] }, null),
                     (new { offersVersion = 1, variants = (object[])[pack], title = "B" }, null)
                 ])
        {
            using var refused = await _owner.PutAsync(Version + "/offers", body);
            var problem = await refused.ExpectAsync(HttpStatusCode.BadRequest);
            if (code is not null)
                Assert.Equal(code, Assert.Single(problem.GetProperty("errors").GetProperty("variants").EnumerateArray()).Text("code"));
        }
        foreach (var (price, availability, field, code) in ((string, string, string, string)[])
                 [
                     ("0", "available", "priceThb", "price_invalid"), ("1.001", "available", "priceThb", "price_invalid"),
                     ("1", "hidden", "availability", "availability_invalid")
                 ])
        {
            using var refused = await ChangeAsync(1, price, availability);
            var errors = (await refused.ExpectAsync(HttpStatusCode.BadRequest)).GetProperty("errors");
            Assert.Equal(code, Assert.Single(errors.GetProperty($"variants[0].{field}").EnumerateArray()).Text("code"));
        }

        const string email = "staff@example.test";
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", BrandRights.StorefrontManage);
        var staff = await _api.SignedInAsync(account);
        var (_, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await staff.PutAsync(Version + "/offers", Body(1, "1", "available")).ExpectAsync(HttpStatusCode.Forbidden);
        await other.PutAsync(Version + "/offers", Body(1, "1", "available")).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await _owner.PutAsync($"{_product.Path}/revisions/{Guid.NewGuid()}/offers", Body(1, "1", "available"))
            .ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");

        Assert.Equal(before, await LiveAsync());
        Assert.Equal(_product.Version, (await _owner.GetAsync(_product.Path)).GetProperty("version").GetInt32());
    }

    /// <summary>US-063-AC05.</summary>
    [Fact]
    public async Task ANewPriceDoesNotShowAHiddenProduct()
    {
        await _operator.EnforceAsync(_brand, "restriction", "product", Guid.Parse(_product.Path["products/".Length..]));

        await ChangeAsync(1, "110", "available").ExpectAsync(HttpStatusCode.OK);

        Assert.Equal("2: 120.50 available, live 110.00 available", await LiveAsync());
        Assert.True((await _owner.GetAsync(_product.Path)).GetProperty("isRestricted").GetBoolean());
        using var scope = _api.Services.CreateScope();
        Assert.Empty(await scope.ServiceProvider.GetRequiredService<IPublishedProducts>().ListAsync(_brand, 0, 10, CancellationToken));
    }

    /// <summary>US-058-AC05: the three ways in which a product can be available again.</summary>
    [Fact]
    public async Task ARestockIsRecordedOnceHoweverTheProductComesBack()
    {
        // By a live change, and then again too early.
        await ChangeAsync(1, "120.50", "sold_out").ExpectAsync(HttpStatusCode.OK);
        await ChangeAsync(2, "120.50", "available").ExpectAsync(HttpStatusCode.OK);
        Assert.Empty(await RestocksAsync());
        await ChangeAsync(3, "120.50", "sold_out").ExpectAsync(HttpStatusCode.OK);
        await MissingForADayAsync();
        await ChangeAsync(4, "120.50", "available").ExpectAsync(HttpStatusCode.OK);
        var recorded = Assert.Single(await RestocksAsync());
        Assert.Equal(_api.Clock.GetUtcNow(), DateTimeOffset.Parse(recorded, CultureInfo.InvariantCulture), TimeSpan.FromMilliseconds(1));
        await ChangeAsync(5, "120.50", "sold_out").ExpectAsync(HttpStatusCode.OK);
        await MissingForADayAsync();
        await ChangeAsync(6, "120.50", "available").ExpectAsync(HttpStatusCode.OK);
        Assert.Single(await RestocksAsync());

        // By a new version.
        await ChangeAsync(7, "120.50", "sold_out").ExpectAsync(HttpStatusCode.OK);
        await MissingForADayAsync(daysSinceLast: 8);
        await PublishAvailableAsync();
        Assert.Equal(2, (await RestocksAsync()).Count);

        // Passing a version that is sold out is no restock, although it was published with stock.
        await ChangeAsync(1, "120.50", "sold_out").ExpectAsync(HttpStatusCode.OK);
        await MissingForADayAsync(daysSinceLast: 8);
        var review = ReviewPath(_brand, _product);
        await _operator.ReviewListingAsync(review, _revision, 1, "Synthetic reason").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideListingAsync(review, _revision, "passed", version: 2).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(2, (await RestocksAsync()).Count);

        // By a version that passes its review, and not before.
        await _operator.ReviewListingAsync(review, _revision, 3, "Synthetic reason").ExpectAsync(HttpStatusCode.NoContent);
        await PublishAvailableAsync();
        Assert.Equal(2, (await RestocksAsync()).Count);
        await _operator.DecideListingAsync(review, _revision, "passed").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(3, (await RestocksAsync()).Count);

        Task MissingForADayAsync(int daysSinceLast = 0) => DatabaseFixture.ExecuteAsync(Database.Migrator, $"""
            UPDATE catalogue.products SET off_sale_since = off_sale_since - interval '25 hours';
            UPDATE catalogue.restocks SET occurred_at = occurred_at - interval '{daysSinceLast} days'
            """);

        async Task PublishAvailableAsync()
        {
            var version = (await _owner.GetAsync(_product.Path)).GetProperty("version").GetInt32();
            await EditDraftAsync(version, "120.50");
            _revision = (await _owner.ExpectAsync(HttpStatusCode.Created, _product.Path + "/publish",
                new { version = version + 1 })).GetProperty("id").GetGuid();
        }
    }

    private Task<IReadOnlyList<string>> RestocksAsync() =>
        QueryAsync("SELECT to_json(occurred_at)#>>'{}' FROM catalogue.restocks");

    private object Body(int offersVersion, string priceThb, string availability) =>
        new { offersVersion, variants = new[] { new { id = _pack, priceThb, availability } } };

    private Task<HttpResponseMessage> ChangeAsync(int offersVersion, string priceThb, string availability) =>
        _owner.PutAsync(Version + "/offers", Body(offersVersion, priceThb, availability));

    private async Task<JsonElement> SavedAsync(int offersVersion, string priceThb, string availability)
    {
        using var response = await ChangeAsync(offersVersion, priceThb, availability);
        return await response.ExpectAsync(HttpStatusCode.OK);
    }

    private async Task EditDraftAsync(int version, string priceThb, string availability = "available")
    {
        var pack = (await _owner.GetAsync(_product.Path)).GetProperty("variants")[0];
        await _owner.PutAsync(_product.Path, _product.Edit with
        {
            Version = version,
            Variants =
            [
                new
                {
                    id = _pack, grams = pack.GetProperty("grams").GetInt32(), format = pack.GetProperty("format").GetGuid(),
                    priceThb, availability
                }
            ]
        }).ExpectAsync(HttpStatusCode.OK);
    }

    private async Task<string> LiveAsync()
    {
        var content = await _owner.GetAsync(Version);
        var row = Assert.Single(content.GetProperty("variants").EnumerateArray());
        return $"{content.GetProperty("offersVersion").GetInt32()}: {row.Text("priceThb")} {row.Text("availability")}, "
            + $"live {row.Text("livePriceThb")} {row.Text("liveAvailability")}";
    }

    private static (string?, string?, string?) Offer(JsonElement row) =>
        (row.Text("id"), row.Text("priceThb"), row.Text("availability"));

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
