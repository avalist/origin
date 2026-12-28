using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-008 and TF-07: what operators can do with brands.</summary>
public sealed class BrandTests(DatabaseFixture database) : DatabaseTest(database), IAsyncLifetime
{
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    [Fact]
    public async Task ARegisteredBrandIsShownAndAuditedWithItselfAsTheScope()
    {
        var created = await _operator.ExpectAsync(
            HttpStatusCode.Created, "brands", Brands.Details("  Synthetic roaster ", "matcha", "coffee"));

        var id = created.GetProperty("id").GetGuid();
        var brand = await _operator.GetAsync($"brands/{id}");
        Assert.Equal("Synthetic roaster", brand.Text("name"));
        Assert.Equal(["coffee", "matcha"], Categories(brand));
        Assert.Equal("none", brand.Text("ownerState"));
        Assert.Equal(1, brand.GetProperty("version").GetInt32());
        Assert.Equal([$"brand.registered brand {id} brand {id} success"], await AuditAsync());
    }

    [Fact]
    public async Task TheCountsAreUpdatedPastTwelveBrands()
    {
        for (var number = 1; number <= 12; number++)
        {
            await _operator.RegisterBrandAsync($"Synthetic brand {number}");
            _api.Clock.Advance(TimeSpan.FromSeconds(1));
        }

        await _operator.ExpectAsync(HttpStatusCode.Created, "brands", Brands.Details("Thirteenth", "coffee", "tea"));

        var first = await _operator.GetAsync("brands?limit=10");
        var second = await _operator.GetAsync($"brands?limit=10&cursor={first.Text("nextCursor")}");
        Assert.Equal("Thirteenth", first.GetProperty("items")[0].Text("name"));
        Assert.Equal(10, first.GetProperty("items").GetArrayLength());
        Assert.Equal(3, second.GetProperty("items").GetArrayLength());
        Assert.Null(second.Text("nextCursor"));
        Assert.Equal(["coffee 13", "tea 1", "matcha 0", "craft_chocolate 0"],
            first.GetProperty("categoryTotals").EnumerateArray()
                .Select(total => $"{total.Text("category")} {total.GetProperty("brands").GetInt32()}"));
        foreach (var query in (string[])["limit=0", "limit=101", "cursor=nonsense"])
            Assert.Equal(HttpStatusCode.BadRequest, await _operator.StatusAsync($"brands?{query}"));
    }

    [Fact]
    public async Task AChangeNeedsTheVersionSeenAndIsAudited()
    {
        var id = await _operator.RegisterBrandAsync();

        Assert.Equal((HttpStatusCode.NoContent, null), await _operator.ChangeBrandAsync(id, "New name", 1, "tea"));
        Assert.Equal((HttpStatusCode.Conflict, "brand_changed"),
            await _operator.ChangeBrandAsync(id, "Older page", 1, "coffee"));

        var brand = await _operator.GetAsync($"brands/{id}");
        Assert.Equal("New name", brand.Text("name"));
        Assert.Equal(["tea"], Categories(brand));
        Assert.Equal(2, brand.GetProperty("version").GetInt32());
        Assert.Equal(["brand.changed", "brand.registered"],
            (await AuditAsync()).Select(record => record.Split(' ')[0]).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task AnUnknownBrandDoesNotExist()
    {
        var id = Guid.CreateVersion7();

        Assert.Equal(HttpStatusCode.NotFound, await _operator.StatusAsync($"brands/{id}"));
        Assert.Equal((HttpStatusCode.NotFound, "brand_unknown"), await _operator.ChangeBrandAsync(id, "Name", 1, "tea"));
    }

    [Fact]
    public async Task InvalidDetailsAreRefusedAndSaveNothing()
    {
        (object Body, string Field)[] cases =
        [
            (new { name = "  ", categories = (string[])["coffee"] }, "name"),
            (new { name = new string('n', 121), categories = (string[])["coffee"] }, "name"),
            (new { name = "two\nlines", categories = (string[])["coffee"] }, "name"),
            (new { name = "a\0b", categories = (string[])["coffee"] }, "name"),
            (new { categories = (string[])["coffee"] }, "name"),
            (new { name = "Brand" }, "categories"),
            (new { name = "Brand", categories = Array.Empty<string>() }, "categories"),
            (new { name = "Brand", categories = (string[])["wine"] }, "categories"),
            (new { name = "Brand", categories = (string[])["tea", "tea"] }, "categories")
        ];

        foreach (var (body, field) in cases)
        {
            var problem = await _operator.ExpectAsync(HttpStatusCode.BadRequest, "brands", body);
            Assert.Equal(field, Assert.Single(problem.GetProperty("errors").EnumerateObject()).Name);
        }

        Assert.Empty((await _operator.GetAsync("brands")).GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task ASignedInAccountWithoutThePermissionIsDenied()
    {
        var id = await _operator.RegisterBrandAsync();
        await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM identity.user_roles");

        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("brands"));
        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync($"brands/{id}"));
        await _operator.RefusedAsync(HttpStatusCode.Forbidden, "permission_denied", "brands", Brands.Details());
        Assert.Equal((HttpStatusCode.Forbidden, "permission_denied"),
            await _operator.ChangeBrandAsync(id, "Name", 1, "tea"));
        Assert.Equal(["1"], await DatabaseFixture.QueryAsync(Database.App, "SELECT count(*)::text FROM seller.brands"));
    }

    [Fact]
    public async Task AnUnknownBrandCannotBeApprovedOrPaused()
    {
        var id = Guid.CreateVersion7();

        await _operator.RefusedAsync(HttpStatusCode.NotFound, "brand_unknown",
            Stages.Path("brand_onboarding", "approve"), Stages.Approval(brandId: id));
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "brand_unknown",
            Stages.Path("brand_onboarding", "pause"), Stages.Pausing(id));

        Assert.Equal(["0"],
            await DatabaseFixture.QueryAsync(Database.App, "SELECT count(*)::text FROM operations.stage_states"));
    }

    [Fact]
    public async Task StageControlsNameTheBrand()
    {
        var id = await _operator.RegisterBrandAsync("Synthetic roaster");
        await _operator.PauseAsync("public_publishing", id);

        var brand = Assert.Single(
            (await _operator.ControlAsync("public_publishing")).GetProperty("brands").EnumerateArray());

        Assert.Equal("Synthetic roaster", brand.Text("brandName"));
    }

    private static IEnumerable<string?> Categories(JsonElement brand) =>
        brand.GetProperty("categories").EnumerateArray().Select(item => item.GetString());

    private Task<IReadOnlyList<string>> AuditAsync() => DatabaseFixture.QueryAsync(Database.App, """
        SELECT concat_ws(' ', action, target_type, target_id, scope_type, scope_id, outcome) FROM audit.records
        WHERE action LIKE 'brand.%' ORDER BY occurred_at
        """);
}
