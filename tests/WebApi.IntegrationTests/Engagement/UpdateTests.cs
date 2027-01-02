using System.Net;
using System.Text.Json;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Engagement;

/// <summary>US-058: what a brand writes for its followers. What operators do about it is in the tests of Seller.</summary>
public sealed class UpdateTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Updates = "updates";
    private const string Text = "ชาล็อตใหม่มาแล้ว\nชงได้วันนี้";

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
        await _operator.ApproveAsync("public_publishing");
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-058-AC01 and AC02.</summary>
    [Fact]
    public async Task AnEditKeepsTheDateAndADeletedUpdateIsGone()
    {
        var (product, _) = await _owner.PassedProductAsync(_operator, _brand);
        var productId = Guid.Parse(product.Path["products/".Length..]);
        var written = await _owner.ExpectAsync(HttpStatusCode.Created, Updates, new { text = $" {Text} ", productId });
        Assert.Equal((Text, "ชาตัวอย่าง", null, 1), (written.Text("text"), written.Text("productTitle"), written.Text("editedAt"),
            written.GetProperty("version").GetInt32()));
        var id = written.GetProperty("id").GetGuid();
        var publishedAt = Assert.Single(await ListAsync()).GetProperty("publishedAt").GetDateTimeOffset();

        // The product can stay after it was taken down, but nobody can choose it again.
        await _owner.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PostAsync(Updates, new { text = Text, productId }).ExpectAsync(HttpStatusCode.BadRequest);
        // Saving the same again is no edit.
        await EditAsync(id, new { version = 1, text = Text, productId }).ExpectAsync(HttpStatusCode.OK);
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await EditAsync(id, new { version = 1, text = "แก้ไขแล้ว", productId }).ExpectAsync(HttpStatusCode.OK);
        await EditAsync(id, new { version = 1, text = Text, productId }).ExpectAsync(HttpStatusCode.Conflict, "update_changed");

        var edited = Assert.Single(await ListAsync());
        Assert.Equal(("แก้ไขแล้ว", productId.ToString(), null, 2, publishedAt), (edited.Text("text"), edited.Text("productId"),
            edited.Text("productTitle"), edited.GetProperty("version").GetInt32(), edited.GetProperty("publishedAt").GetDateTimeOffset()));
        Assert.Equal(_api.Clock.GetUtcNow(), edited.GetProperty("editedAt").GetDateTimeOffset(), TimeSpan.FromMilliseconds(1));

        await _owner.DeleteAsync($"{Updates}/{id}").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await ListAsync());
        await _owner.DeleteAsync($"{Updates}/{id}").ExpectAsync(HttpStatusCode.NotFound, "update_unknown");
        await EditAsync(id, new { version = 3, text = Text }).ExpectAsync(HttpStatusCode.NotFound, "update_unknown");

        Assert.Equal([$"update.changed {id} {_brand}", $"update.deleted {id} {_brand}", $"update.published {id} {_brand}"],
            await QueryAsync("""
                SELECT concat_ws(' ', action, target_id, scope_id) FROM audit.records
                WHERE target_type = 'update' AND actor_type = 'brand_user' ORDER BY action
                """));
        Assert.Empty(await QueryAsync("SELECT 'found' FROM audit.records r WHERE r::text LIKE '%แก้ไขแล้ว%' OR r::text LIKE '%ชาล็อตใหม่%'"));
    }

    /// <summary>US-058-AC01: who is refused.</summary>
    [Fact]
    public async Task OnlyWhoeverManagesTheStorefrontOfAnApprovedBrandCanWrite()
    {
        var staff = await StaffAsync("staff@example.test", BrandRights.StorefrontManage);
        var bare = await StaffAsync("bare@example.test", BrandRights.ProductsManage);
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var (foreign, _) = await other.PassedProductAsync(_operator, otherBrand);
        var body = new { text = Text };

        var id = (await staff.ExpectAsync(HttpStatusCode.Created, Updates, body)).GetProperty("id").GetGuid();
        await bare.PostAsync(Updates, body).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        Assert.Equal(HttpStatusCode.Forbidden, await bare.StatusAsync(Updates));
        Assert.Empty((await other.GetAsync(Updates)).GetProperty("items").EnumerateArray());
        await other.PutAsync($"{Updates}/{id}", new { version = 1, text = "x" }).ExpectAsync(HttpStatusCode.NotFound, "update_unknown");
        await other.DeleteAsync($"{Updates}/{id}").ExpectAsync(HttpStatusCode.NotFound, "update_unknown");
        await RefusedFieldAsync(new { text = Text, productId = foreign.Path["products/".Length..] }, "update_product_invalid");
        await RefusedFieldAsync(new { text = " " }, "update_text_invalid");

        await _operator.PauseAsync("public_publishing", _brand);
        await RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _operator.ReopenAsync("public_publishing", 1, _brand);
        await DatabaseFixture.ExecuteAsync(Database.Migrator, "UPDATE seller.brands SET slug = NULL");
        await RefusedAsync(HttpStatusCode.Conflict, "shop_address_required");
        await _operator.EnforceAsync(_brand, "restriction", "brand");
        await RefusedAsync(HttpStatusCode.Forbidden, "update_scope_denied");

        // Reading and deleting still work.
        Assert.Equal(Text, Assert.Single(await ListAsync()).Text("text"));
        await _owner.DeleteAsync($"{Updates}/{id}").ExpectAsync(HttpStatusCode.NoContent);

        async Task RefusedAsync(HttpStatusCode status, string code)
        {
            await _owner.PostAsync(Updates, body).ExpectAsync(status, code);
            await EditAsync(id, new { version = 1, text = "x" }).ExpectAsync(status, code);
        }

        async Task RefusedFieldAsync(object sent, string code)
        {
            using var response = await _owner.PostAsync(Updates, sent);
            Assert.Contains(code, (await response.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);
        }
    }

    /// <summary>US-058-AC03.</summary>
    [Fact]
    public async Task ABrandWritesAtMostThreeOnOneDay()
    {
        var answers = await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => _owner.PostAsync(Updates, new { text = Text })));
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Created, HttpStatusCode.Conflict],
            answers.Select(answer => answer.StatusCode).Order());
        foreach (var answer in answers)
            answer.Dispose();

        await _owner.DeleteAsync($"{Updates}/{(await ListAsync())[0].GetProperty("id").GetGuid()}").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PostAsync(Updates, new { text = Text }).ExpectAsync(HttpStatusCode.Conflict, "update_limit");
        Assert.Equal(0, await LeftTodayAsync());

        // One of them was written on the day before.
        await DatabaseFixture.ExecuteAsync(Database.App, """
            UPDATE engagement.updates SET published_at = published_at - interval '1 day'
            WHERE id = (SELECT id FROM engagement.updates WHERE deleted_at IS NULL LIMIT 1)
            """);
        Assert.Equal(1, await LeftTodayAsync());
        await _owner.PostAsync(Updates, new { text = Text }).ExpectAsync(HttpStatusCode.Created);
        await _owner.PostAsync(Updates, new { text = Text }).ExpectAsync(HttpStatusCode.Conflict, "update_limit");
    }

    /// <summary>Two share the moment at which the first page ends.</summary>
    [Fact]
    public async Task OlderPagesRepeatAndSkipNothing()
    {
        await DatabaseFixture.ExecuteAsync(Database.App, $"""
            INSERT INTO engagement.updates (id, brand_id, text, published_by, published_at, version)
            SELECT gen_random_uuid(), '{_brand}', n::text, gen_random_uuid(), now() - (n / 2) * interval '1 day', 1
            FROM generate_series(1, 25) AS n
            """);

        foreach (var (browser, path) in new[] { (_owner, Updates), (_operator, $"brands/{_brand}/updates") })
        {
            var first = await browser.GetAsync(path);
            var second = await browser.GetAsync($"{path}?before={first.Text("next")}");
            JsonElement[] all = [.. first.GetProperty("items").EnumerateArray(), .. second.GetProperty("items").EnumerateArray()];

            Assert.Equal((20, null), (first.GetProperty("items").GetArrayLength(), second.Text("next")));
            Assert.Equal(Enumerable.Range(1, 25), all.Select(item => int.Parse(item.Text("text")!, null)).Order());
            var dates = all.Select(item => item.GetProperty("publishedAt").GetDateTimeOffset()).ToList();
            Assert.Equal(dates.OrderDescending(), dates);

            using var refused = await browser.RawGetAsync($"{path}?before=x");
            Assert.Contains("cursor_invalid", (await refused.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);
        }
    }

    private async Task<AdminBrowser> StaffAsync(string email, string right)
    {
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", right);
        return await _api.SignedInAsync(account);
    }

    private Task<HttpResponseMessage> EditAsync(Guid id, object body) => _owner.PutAsync($"{Updates}/{id}", body);

    private async Task<IReadOnlyList<JsonElement>> ListAsync() =>
        [.. (await _owner.GetAsync(Updates)).GetProperty("items").EnumerateArray()];

    private async Task<int> LeftTodayAsync() => (await _owner.GetAsync(Updates)).GetProperty("leftToday").GetInt32();

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
