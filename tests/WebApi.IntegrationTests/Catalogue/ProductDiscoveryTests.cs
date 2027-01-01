using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>
/// US-027, US-028, US-056 and TF-15-TC04: search, filters, counts, orders and related products over five products of two
/// brands in all categories.
/// From the newest: bar, uji, alpine, night, doi.
/// </summary>
public sealed class ProductDiscoveryTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private readonly Dictionary<Guid, string> _names = [];
    private AdminApi _api = null!;
    private Guid _mok;
    private Guid _quiet;
    private AdminBrowser _admin = null!;
    private AdminBrowser _mokOwner = null!;
    private AdminBrowser _quietOwner = null!;
    private (string Path, Guid Revision) _doi;
    private (string Path, Guid Revision) _night;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _admin = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_mok, _, _mokOwner) = await _api.ApprovedSellerAsync(Database, _admin);
        (_quiet, _, _quietOwner) = await _api.ApprovedSellerAsync(Database, _admin, "quiet@example.test");
        await ExecuteAsync($$"""
            UPDATE seller.submissions SET categories = '{coffee,tea,matcha,craft_chocolate}',
                public_name = CASE brand_id WHEN '{{_mok}}' THEN 'ดอยหมอก' ELSE 'Quiet Leaf' END
            """);
        // The first product of a brand needs a review. After that, the brand publishes by itself.
        foreach (var (brand, owner) in new[] { (_mok, _mokOwner), (_quiet, _quietOwner) })
        {
            var (first, _) = await owner.PassedProductAsync(_admin, brand);
            await owner.PostAsync(first.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        }
        await _admin.ApproveAsync("public_publishing");

        _doi = await PublishAsync(_mokOwner, "doi", "coffee", "ดอยช้าง เบลนด์", "ส้ม น้ำตาลทรายแดง",
            ["fresh", "sweet"], "fruity", [("origin", "chiang_rai"), ("process", "washed"), ("roast", "light")],
            ("whole_bean", "250.00", "available"));
        _night = await PublishAsync(_quietOwner, "night", "coffee", "Night Train 100%", "molasses",
            ["intense", "sweet"], "chocolate", [("origin", "nan"), ("process", "natural"), ("roast", "dark")],
            ("whole_bean", "500.00", "available"), ("whole_bean", "200.00", "sold_out"));
        await PublishAsync(_quietOwner, "alpine", "tea", "Alpine Oolong", "orchid",
            ["smooth"], "floral", [("origin", "chiang_rai"), ("type", "oolong"), ("processing", "oxidized")],
            ("loose_leaf", "320.00", "available"), ("tea_bag", "90.00", "sold_out"));
        await PublishAsync(_mokOwner, "uji", "matcha", "เช้าใหม่", "ถั่วเขียว",
            ["sweet"], "umami", [("origin", "uji"), ("intended_use", "latte")], ("powder", "590.00", "available"));
        await PublishAsync(_quietOwner, "bar", "craft_chocolate", "Dark Bar 70", "raisin",
            ["intense"], "fruity", [("cacao_origin", "chumphon"), ("type", "dark")], ("bar", "180.00", "available"));
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-028-AC01 and TF-15-TC02, TC04. Each search names every product that it finds, the best match first.</summary>
    [Fact]
    public async Task SearchesInThaiAndEnglishFindTheRightProductsBestMatchFirst()
    {
        foreach (var (search, expected) in new[]
                 {
                     ("ดอยช้าง เบลนด์", "doi"), ("ดอยชางเบลนด", "doi"), ("night TRAIN", "night"), ("rain", "night"),
                     // The brand, then a note.
                     ("quiet", "bar alpine night"), ("หมอก", "uji doi"), ("orchid", "alpine"), ("น้ำตาล", "doi"),
                     // Current labels, codes and listed words, also of the category.
                     ("ชาอู่หลง", "alpine"), ("oolong", "alpine"), ("อูหลง", "alpine"), ("chiang rai", "alpine doi"),
                     ("coffee", "night doi"), ("มัจฉะ", "uji"), ("คั่วเข้ม", "night"),
                     // The title begins with it, and then a roast.
                     ("dark", "bar night"), ("ช็อคโกแลต", "bar night"),
                     // Without spaces, and with words in different places.
                     ("กาแฟคั่วอ่อน", "doi"), ("กาแฟดอยช้าง", "doi"), ("กาแฟ เชียงราย", "doi"), ("coffee orchid", ""),
                     ("100%", "night"), ("nothing", ""), ("%", "bar uji alpine doi night")
                 })
            Assert.Equal((search, expected), (search, await ListAsync($"q={Uri.EscapeDataString(search)}")));
    }

    /// <summary>US-027-AC01 and AC02, US-028-AC02.</summary>
    [Fact]
    public async Task FiltersNarrowAndCountWithTheOtherFilters()
    {
        // The main taste comes first, although doi is older.
        Assert.Equal("uji night doi", await ListAsync("taste=sweet"));
        Assert.Equal("night doi", await ListAsync("category=coffee&tag=fruity&tag=chocolate"));
        Assert.Equal("doi", await ListAsync("category=coffee&tag=fruity&tag=chocolate&taste=fresh"));
        // Tea has no roast, and without a category there are no tags to choose.
        Assert.Equal("alpine", await ListAsync("category=tea&roast=dark"));
        Assert.Equal("bar uji alpine doi night", await ListAsync("tag=floral"));
        Assert.Equal("", await ListAsync("brand=unknown"));
        Assert.Equal("", await ListAsync("category=unknown"));

        var tea = await PageAsync("category=tea");
        Assert.Equal(["category", "taste", "brand", "available", "tag", "origin", "type", "processing", "format"],
            tea.GetProperty("filters").EnumerateArray().Select(filter => filter.Text("field")));
        Assert.Equal("coffee กาแฟ 2, craft_chocolate คราฟต์ช็อกโกแลต 1, tea ชา 1 chosen, matcha มัทฉะ 1", Options(tea, "category"));
        Assert.Equal("tea_bag ถุงชา 1, loose_leaf ใบชา 1", Options(tea, "format"));

        var coffee = await PageAsync($"category=coffee&origin=nan&taste=sweet&brand=shop-{_quiet:N}&brand=gone");
        Assert.Equal("nan น่าน 1 chosen", Options(coffee, "origin"));
        Assert.Equal("intense เข้มข้น 1, sweet หอมหวาน 1 chosen", Options(coffee, "taste"));
        Assert.Equal($"gone gone 0 chosen, shop-{_quiet:N} Quiet Leaf 1 chosen", Options(coffee, "brand"));
        // Nan is not an origin of tea, so tea has nothing, and the other brand has no such coffee.
        Assert.Equal("coffee กาแฟ 1 chosen", Options(coffee, "category"));
    }

    /// <summary>US-028-AC03 and AC04.</summary>
    [Fact]
    public async Task OneSizeMustFitWithItsLiveValues()
    {
        Assert.Equal("bar doi", await ListAsync("maxPrice=300"));
        Assert.Equal("", await ListAsync("category=tea&format=tea_bag&available=true"));
        var bags = await PageAsync("category=tea&format=tea_bag");
        Assert.Equal(("alpine", ""), (Names(bags), Options(bags, "available")));

        var sizes = (await _quietOwner.GetAsync(_night.Path)).GetProperty("variants").EnumerateArray()
            .Select(size => size.GetProperty("id").GetGuid()).ToList();
        await _quietOwner.PutAsync($"{_night.Path}/revisions/{_night.Revision}/offers", new
        {
            offersVersion = 1,
            variants = sizes.Select(id => new { id, priceThb = "150.00", availability = "available" })
        }).ExpectAsync(HttpStatusCode.OK);

        Assert.Equal("bar night doi", await ListAsync("maxPrice=300&sort=newest"));
        Assert.Equal("night bar doi alpine uji", await ListAsync("sort=price"));
        Assert.Equal("night", await ListAsync("minPrice=150&maxPrice=150"));
    }

    /// <summary>US-028-AC05.</summary>
    [Fact]
    public async Task EachOrderIsCompleteAndPagesRepeatAndSkipNothing()
    {
        Assert.Equal("bar uji alpine doi night", await ListAsync(""));
        Assert.Equal("bar uji alpine night doi", await ListAsync("sort=newest"));
        // By the price on the card, so a cheaper size that is sold out does not count.
        var byPrice = await PageAsync("sort=price");
        Assert.Equal("bar doi alpine night uji", Names(byPrice));
        Assert.Equal(["180.00", "250.00", "320.00", "500.00", "590.00"],
            byPrice.GetProperty("items").EnumerateArray().Select(item => item.Text("lowestPriceThb")));

        // Thirty more products that were published at the same moment as night.
        await ExecuteAsync($"""
            DO $$
            DECLARE source uuid := '{_names.Single(pair => pair.Value == "night").Key}'; copy uuid; target record;
            BEGIN
                FOR i IN 1..30 LOOP
                    copy := gen_random_uuid();
                    FOR target IN
                        SELECT c.table_name, CASE c.table_name WHEN 'products' THEN 'id' ELSE 'product_id' END AS key,
                            string_agg(quote_ident(c.column_name), ',') AS columns
                        FROM information_schema.columns c
                        JOIN (VALUES ('products', 1), ('listing_revisions', 2), ('revision_variants', 3), ('revision_terms', 4))
                            AS copied (name, step) ON copied.name = c.table_name
                        WHERE c.table_schema = 'catalogue' AND c.is_generated = 'NEVER'
                        GROUP BY c.table_name, copied.step ORDER BY copied.step
                    LOOP
                        EXECUTE format('INSERT INTO catalogue.%1$I (%2$s) SELECT %3$s FROM catalogue.%1$I WHERE %4$I = $2',
                            target.table_name, target.columns,
                            array_to_string(ARRAY(SELECT CASE name WHEN target.key THEN '$1' ELSE name END
                                FROM unnest(string_to_array(target.columns, ',')) AS name), ','), target.key)
                        USING copy, source;
                    END LOOP;
                END LOOP;
            END $$
            """);
        foreach (var sort in new[] { "", "sort=newest", "sort=price", "q=train" })
        {
            var (first, second) = (await PageAsync(sort), await PageAsync(sort + "&page=2"));
            var total = sort == "q=train" ? 31 : 35;
            Assert.Equal((total, 2), (first.GetProperty("total").GetInt32(), first.GetProperty("pageCount").GetInt32()));
            Assert.Equal((24, total - 24), (Ids(first).Count, Ids(second).Count));
            Assert.Equal(total, Ids(first).Concat(Ids(second)).Distinct().Count());
        }
    }

    /// <summary>US-028-AC06.</summary>
    [Fact]
    public async Task AnUnusableSearchIsAnErrorWithoutWhatWasTyped()
    {
        using var response = await _api.PublicGetAsync("products?minPrice=secretword");
        var body = await response.Content.ReadAsStringAsync(CancellationToken);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("search_invalid", body, StringComparison.Ordinal);
        Assert.DoesNotContain("secretword", body, StringComparison.Ordinal);
    }

    /// <summary>TF-15-TC03: one character can be several words in the normalized form, and a word can have many parts.</summary>
    [Fact]
    public async Task TheSizeOfASearchIsLimitedAfterItIsNormalized()
    {
        using var refused = await _api.PublicGetAsync("products?q=" + Uri.EscapeDataString(new string('\uFDFA', 100)));
        var body = await refused.Content.ReadAsStringAsync(CancellationToken);
        var parts = string.Concat(Enumerable.Range(0, 33).Select(i => "ชา" + (char)('ก' + i)));
        using var split = await _api.PublicGetAsync("products?q=" + Uri.EscapeDataString(parts));

        Assert.Equal(HttpStatusCode.BadRequest, refused.StatusCode);
        Assert.Contains("search_invalid", body, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.OK, split.StatusCode);
    }

    /// <summary>US-056-AC01 and AC02. Each product is newer than the one before.</summary>
    [Fact]
    public async Task RelatedProductsAreTheMostSimilarOnesThatCanBeBoughtNow()
    {
        Assert.Equal("night", await RelatedAsync(_mok, _doi));
        var twin = await PublishCoffeeAsync(_quietOwner, "twin", ["fresh", "sweet"], "floral");
        var fruity = await PublishCoffeeAsync(_quietOwner, "fruity", ["fresh"], "fruity");
        await PublishCoffeeAsync(_quietOwner, "plain", ["fresh"], "floral");
        var older = await PublishCoffeeAsync(_mokOwner, "older", ["sweet"], "floral");
        var newer = await PublishCoffeeAsync(_mokOwner, "newer", ["sweet"], "floral");
        await PublishCoffeeAsync(_mokOwner, "tagged", ["smooth"], "fruity");
        await PublishCoffeeAsync(_mokOwner, "stranger", ["smooth"], "floral");

        // Two of each brand, although plain has the same main taste too.
        Assert.Equal("twin fruity newer older", await RelatedAsync(_mok, _doi));

        var size = (await _quietOwner.GetAsync(twin.Path)).GetProperty("variants")[0].GetProperty("id").GetGuid();
        await _quietOwner.PutAsync($"{twin.Path}/revisions/{twin.Revision}/offers", new
        {
            offersVersion = 1, variants = (object[])[new { id = size, priceThb = "250.00", availability = "sold_out" }]
        }).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal("fruity plain newer older", await RelatedAsync(_mok, _doi));
        await _quietOwner.PostAsync(fruity.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal("plain newer older night", await RelatedAsync(_mok, _doi));
        // One shared tag is enough, but the stranger shares nothing.
        await _mokOwner.PostAsync(newer.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await _mokOwner.PostAsync(older.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal("plain night tagged", await RelatedAsync(_mok, _doi));

        await _admin.EnforceAsync(_quiet, "restriction", "brand", null);
        Assert.Equal("tagged", await RelatedAsync(_mok, _doi));
        await _api.PublicGetAsync(RelatedPath(_quiet, _night)).ExpectAsync(HttpStatusCode.NotFound, "page_unknown");
    }

    private Task<(string Path, Guid Revision)> PublishCoffeeAsync(AdminBrowser owner, string name, string[] tastes, string tag) =>
        PublishAsync(owner, name, "coffee", name, "note", tastes, tag,
            [("origin", "nan"), ("process", "natural"), ("roast", "dark")], ("whole_bean", "250.00", "available"));

    private static string RelatedPath(Guid brand, (string Path, Guid Revision) product) =>
        $"shops/shop-{brand:N}/{product.Path}/related";

    private async Task<string> RelatedAsync(Guid brand, (string Path, Guid Revision) product) =>
        Names(await AnswerAsync(RelatedPath(brand, product)));

    /// <summary>Publishes a product a minute after the one before, and gives it a short name for the assertions.</summary>
    private async Task<(string Path, Guid Revision)> PublishAsync(AdminBrowser owner, string name, string category,
        string title, string notes, string[] tastes, string tag, (string Field, string Code)[] attributes,
        params (string Format, string Price, string Availability)[] sizes)
    {
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var terms = (await owner.GetAsync("products/options")).GetProperty("terms").EnumerateArray()
            .Where(term => term.Text("category") == category)
            .ToDictionary(term => (term.Text("field")!, term.Text("code")!), term => term.GetProperty("id").GetGuid());
        var path = $"products/{(await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category, title })).Text("id")}";
        var image = (await owner.ExpectAsync(HttpStatusCode.OK, path + "/images", ImageTests.Upload(1)))
            .GetProperty("imageId").GetGuid();
        var values = attributes.ToDictionary(
            item => JsonNamingPolicy.CamelCase.ConvertName(string.Concat(item.Field.Split('_').Select(part => char.ToUpperInvariant(part[0]) + part[1..]))),
            object (item) => terms[item]);
        if (category == "craft_chocolate")
            values["cacaoPercentage"] = 70;
        await owner.PutAsync(path, new ProductTests.Replacement(2, title, values,
            [
                .. sizes.Select((size, index) => new
                {
                    grams = 50 * (index + 1), format = terms[("format", size.Format)], priceThb = size.Price, availability = size.Availability
                })
            ])
        {
            Description = "รายละเอียด", Notes = notes, Tastes = [.. tastes.Select(taste => terms[("taste", taste)])],
            PrimaryTaste = terms[("taste", tastes[0])], Tags = [terms[("tag", tag)]], ImageIds = [image], CoverImageId = image
        }).ExpectAsync(HttpStatusCode.OK);
        var revision = (await owner.ExpectAsync(HttpStatusCode.Created, path + "/publish", new { version = 3 }))
            .GetProperty("id").GetGuid();
        _names[Guid.Parse(path["products/".Length..])] = name;
        return (path, revision);
    }

    private async Task<string> ListAsync(string query) => Names(await PageAsync(query));

    private Task<JsonElement> PageAsync(string query) => AnswerAsync("products?" + query);

    private async Task<JsonElement> AnswerAsync(string path)
    {
        using var response = await _api.PublicGetAsync(path);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.True(response.Headers.CacheControl?.NoStore);
        return JsonElement.Parse(await response.Content.ReadAsStringAsync(CancellationToken));
    }

    private string Names(JsonElement page) => string.Join(' ', Ids(page).Select(id => _names[id]));

    private static List<Guid> Ids(JsonElement page) =>
        [.. page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetGuid())];

    /// <summary>Empty if the filter is not offered.</summary>
    private static string Options(JsonElement page, string field) => string.Join(", ",
        page.GetProperty("filters").EnumerateArray().Where(filter => filter.Text("field") == field)
            .SelectMany(filter => filter.GetProperty("options").EnumerateArray())
            .Select(option => $"{option.Text("value")} {option.Text("label")} {option.GetProperty("count").GetInt32()}"
                + (option.GetProperty("chosen").GetBoolean() ? " chosen" : "")));

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.Migrator, sql);
}
