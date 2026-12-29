using System.Net;
using Npgsql;
using System.Text.Json;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Catalogue;

public sealed class ProductTests(DatabaseFixture server)
{
    internal sealed record Replacement(int Version, string Title, object Attributes, object[] Variants)
    {
        public string Description { get; init; } = "";
        public string Claims { get; init; } = "";
        public Guid[] Tastes { get; init; } = [];
        public Guid? PrimaryTaste { get; init; }
        public Guid[] Tags { get; init; } = [];
        public Guid[] ImageIds { get; init; } = [];
        public Guid? CoverImageId { get; init; }
        public string? Notes { get; init; }
    }

    [Fact]
    public async Task ConcurrentSelectionsOfTheSameTasteSaveOnceAndReturnAConflict()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAllCategoriesAsync(admin, brand, owner);
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "coffee", title = "A" });
        var path = $"products/{draft.Text("id")}";
        var taste = (await owner.GetAsync("products/options")).GetProperty("terms").EnumerateArray()
            .First(term => term.Text("category") == "coffee" && term.Text("field") == "taste").GetProperty("id").GetGuid();
        var edit = new Replacement(1, "A", new { }, []) { Tastes = [taste], PrimaryTaste = taste };

        // Hold the row until both requests are waiting to write this draft.
        var token = TestContext.Current.CancellationToken;
        await using var connection = new NpgsqlConnection(database.App);
        await connection.OpenAsync(token);
        await using var transaction = await connection.BeginTransactionAsync(token);
        await using var hold = new NpgsqlCommand("SELECT 1 FROM catalogue.drafts FOR UPDATE", connection);
        await hold.ExecuteNonQueryAsync(token);
        var first = owner.PutAsync(path, edit);
        var second = owner.PutAsync(path, edit);
        await using var waiting = new NpgsqlCommand(
            "SELECT count(*) FROM pg_stat_activity WHERE datname = current_database() AND wait_event_type = 'Lock'", connection);
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(TimeSpan.FromSeconds(10));
        await using var refresh = new NpgsqlCommand("SELECT pg_stat_clear_snapshot()", connection);
        while ((long)(await waiting.ExecuteScalarAsync(deadline.Token))! < 2)
        {
            await Task.Delay(20, deadline.Token);
            await refresh.ExecuteNonQueryAsync(deadline.Token);
        }
        await transaction.CommitAsync(token);
        var responses = await Task.WhenAll(first, second);
        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.Conflict], responses.Select(row => row.StatusCode).Order());
        Assert.Equal(2, (await owner.GetAsync(path)).GetProperty("version").GetInt32());
    }

    [Fact]
    public async Task AnOwnerCanResumeAndCompleteTheAttributesOfEachApprovedCategory()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        var categories = await ApproveAllCategoriesAsync(admin, brand, owner);
        var options = await owner.GetAsync("products/options");
        foreach (var category in categories)
        {
            Guid Term(string field) => options.GetProperty("terms").EnumerateArray()
                .First(term => term.Text("category") == category && term.Text("field") == field).GetProperty("id").GetGuid();

            object attributes = category switch
            {
                "coffee" => new { origin = Term("origin"), process = Term("process"), roast = Term("roast") },
                "tea" => new { origin = Term("origin"), type = Term("type"), processing = Term("processing") },
                "matcha" => new { origin = Term("origin"), intendedUse = Term("intended_use") },
                _ => new { cacaoOrigin = Term("cacao_origin"), type = Term("type"), cacaoPercentage = 75 }
            };
            var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category, title = "ตัวอย่าง" });
            var path = $"products/{draft.Text("id")}";
            Assert.Contains("description", draft.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));
            var edit = new Replacement(1, "สินค้า", attributes, []) { Description = "รายละเอียด", Claims = "Synthetic" };
            await owner.PutAsync(path, edit).ExpectAsync(HttpStatusCode.OK);
            var reopened = await owner.GetAsync(path);
            Assert.Equal((category, "สินค้า", "รายละเอียด", "Synthetic", 2),
                (reopened.Text("category"), reopened.Text("title"), reopened.Text("description"), reopened.Text("claims"),
                    reopened.GetProperty("version").GetInt32()));
            Assert.Equal(["images", "tastes", "variants"], reopened.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));
            foreach (var field in JsonSerializer.SerializeToElement(attributes).EnumerateObject())
                Assert.Equal(field.Value.ToString(), reopened.GetProperty("attributes").GetProperty(field.Name).ToString());
        }
        Assert.Equal(2, (await owner.GetAsync("products?offset=2&limit=3")).GetArrayLength());
    }

    [Fact]
    public async Task TasteProfilesRoundTripWithoutChangingPacksOrAddingTerms()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        var categories = await ApproveAllCategoriesAsync(admin, brand, owner);
        var options = await owner.GetAsync("products/options");
        foreach (var category in categories)
        {
            Guid[] Choices(string field) => options.GetProperty("terms").EnumerateArray()
                .Where(term => term.Text("category") == category && term.Text("field") == field && term.Text("code") != "ground")
                .Select(term => term.GetProperty("id").GetGuid()).ToArray();
            var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category, title = "A" });
            var path = $"products/{draft.Text("id")}";
            var pack = new { grams = 100, format = Choices("format")[0], priceThb = "99.00", availability = "available" };
            var edit = new Replacement(1, "A", new { }, [pack]);
            await owner.PutAsync(path, edit).ExpectAsync(HttpStatusCode.OK);
            var packs = (await owner.GetAsync(path)).GetProperty("variants");
            var tastes = Choices("taste");
            var profile = edit with
            {
                Version = 2, Variants = [packs[0]], Tastes = tastes, PrimaryTaste = tastes[1],
                Tags = Choices("tag")[..2], Notes = "หวาน 🍯 Honey"
            };
            await owner.PutAsync(path, profile).ExpectAsync(HttpStatusCode.OK);
            var saved = await owner.GetAsync(path);
            Assert.Equal(tastes.Order(), saved.GetProperty("tastes").EnumerateArray().Select(id => id.GetGuid()));
            Assert.Equal(profile.PrimaryTaste, saved.GetProperty("primaryTaste").GetGuid());
            Assert.Equal(profile.Tags.Order(), saved.GetProperty("tags").EnumerateArray().Select(id => id.GetGuid()));
            Assert.Equal(profile.Notes, saved.Text("notes"));
            Assert.True(JsonElement.DeepEquals(packs, saved.GetProperty("variants")));
            Assert.DoesNotContain("tastes", saved.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));

            var foreign = options.GetProperty("terms").EnumerateArray()
                .First(term => term.Text("category") != category && term.Text("field") == "tag").GetProperty("id").GetGuid();
            var next = profile with { Version = 3, Notes = "changed" };
            await owner.PutAsync(path, next with { Tags = [foreign] }).ExpectAsync(HttpStatusCode.BadRequest);
            await owner.PutAsync(path, next with { PrimaryTaste = null }).ExpectAsync(HttpStatusCode.BadRequest);
            Assert.True(JsonElement.DeepEquals(saved, await owner.GetAsync(path)));
        }
        Assert.True(JsonElement.DeepEquals(options, await owner.GetAsync("products/options")));
    }

    [Fact]
    public async Task RetiredTagsStayVisibleUntilRemovedAndCannotBeRestored()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAsync(admin, brand, owner);
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "coffee", title = "A" });
        var path = $"products/{draft.Text("id")}";
        var tag = (await admin.GetAsync("taxonomy?category=coffee&field=tag"))[0];
        var id = tag.GetProperty("id").GetGuid();
        var edit = new Replacement(1, "A", new { }, []) { Tags = [id] };
        await owner.PutAsync(path, edit).ExpectAsync(HttpStatusCode.OK);
        await admin.PutAsync($"taxonomy/{id}", new { version = 1, label = tag.Text("label"), retired = true })
            .ExpectAsync(HttpStatusCode.OK);
        await owner.PutAsync(path, edit with { Version = 2, Notes = "new" }).ExpectAsync(HttpStatusCode.OK);
        var saved = await owner.GetAsync(path);
        Assert.Equal(id, saved.GetProperty("retiredTerms")[0].GetProperty("id").GetGuid());
        Assert.Contains("tag", saved.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));
        Assert.True(JsonElement.DeepEquals(saved.GetProperty("missing"), (await owner.GetAsync("products"))[0].GetProperty("missing")));
        await owner.PutAsync(path, edit with { Version = 3, Tags = [] }).ExpectAsync(HttpStatusCode.OK);
        await owner.PutAsync(path, edit with { Version = 4 }).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(0, (await owner.GetAsync(path)).GetProperty("tags").GetArrayLength());
    }

    [Fact]
    public async Task RetiredTermsMayBeKeptButCannotBeSelectedAgainAndFailedEditsPreserveTheDraft()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAsync(admin, brand, owner);
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "coffee", title = "A" });
        var path = $"products/{draft.Text("id")}";
        var term = (await admin.GetAsync("taxonomy?category=coffee&field=origin"))[0];
        var origin = term.Text("id");
        Task<HttpResponseMessage> Edit(int version, object attributes) =>
            owner.PutAsync(path, new Replacement(version, "B", attributes, []));

        await Edit(1, new { origin }).ExpectAsync(HttpStatusCode.OK);
        await admin.PutAsync($"taxonomy/{origin}", new { version = 1, label = term.Text("label"), retired = true })
            .ExpectAsync(HttpStatusCode.OK);
        await Edit(2, new { origin }).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal(origin, (await owner.GetAsync(path)).GetProperty("retiredTerms")[0].Text("id"));
        await Edit(3, new { }).ExpectAsync(HttpStatusCode.OK);
        await Edit(3, new { }).ExpectAsync(HttpStatusCode.Conflict, "product_changed");
        using var rejected = await Edit(4, new { origin });
        var problem = await rejected.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("product_term_invalid", problem.GetProperty("errors").GetProperty("attributes.origin")[0].Text("code"));
        await Edit(4, new { roast = origin }).ExpectAsync(HttpStatusCode.BadRequest);
        await Edit(4, new { grade = "unknown" }).ExpectAsync(HttpStatusCode.BadRequest);
        await Edit(4, new { cacaoPercentage = "50" }).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(4, (await owner.GetAsync(path)).GetProperty("version").GetInt32());
        Assert.Equal(["product.created", "product.edited", "product.edited", "product.edited"],
            await DatabaseFixture.QueryAsync(database.App, $"""
                SELECT action FROM audit.records WHERE target_id = '{draft.Text("id")}' AND scope_id = '{brand}'
                    AND actor_type = 'brand_user' ORDER BY action
                """));
    }

    [Fact]
    public async Task DraftsRequireCurrentApprovalCategoryAndActivityAndRemainPrivateToTheBrand()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        Assert.Equal(HttpStatusCode.Forbidden, await owner.StatusAsync("products"));
        await ApproveAsync(admin, brand, owner);
        await owner.PostAsync("products", new { category = "matcha", title = "A" }).ExpectAsync(HttpStatusCode.Forbidden);
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "tea", title = "A" });
        var path = $"products/{draft.Text("id")}";
        var (other, _, second) = await api.BrandWithOwnerAsync(database, admin, "second@example.test");
        await ApproveAsync(admin, other, second);
        await second.RawGetAsync(path).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await second.RawGetAsync($"products/{Guid.NewGuid()}").ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        var edit = new Replacement(1, "B", new { }, []);
        await second.PutAsync(path, edit).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await second.PutAsync($"products/{Guid.NewGuid()}", edit).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        Assert.Equal("A", (await owner.GetAsync(path)).Text("title"));
        Assert.Equal(0, (await second.GetAsync("products")).GetArrayLength());
        await admin.PauseAsync("brand_onboarding", brand);
        Assert.Equal(HttpStatusCode.Forbidden, await owner.StatusAsync(path));
    }

    [Fact]
    public async Task LosingProductRightsEndsStaffAccessInTheSameSession()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAsync(admin, brand, owner);
        const string email = "staff@example.test";
        var account = await api.EnrolledAsync(email, Area.Brand);
        await database.JoinBrandAsync(brand, email, "staff", BrandRights.ProductsManage);
        var staff = await api.SignedInAsync(account);
        var draft = await staff.ExpectAsync(HttpStatusCode.Created, "products", new { category = "tea", title = "A" });
        var member = (await owner.GetAsync("team")).GetProperty("members").EnumerateArray()
            .Single(item => item.Text("email") == email);
        await owner.PutAsync($"team/members/{member.Text("id")}/rights",
            new { version = member.GetProperty("version").GetInt32(), rights = new[] { BrandRights.ReportsRead } })
            .ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync($"products/{draft.Text("id")}"));
    }

    [Fact]
    public async Task PacksKeepTheirIdsAndDetermineAvailabilityUntilRemoved()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAsync(admin, brand, owner);
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "coffee", title = "A" });
        var path = $"products/{draft.Text("id")}";
        var options = (await owner.GetAsync("products/options")).GetProperty("terms").EnumerateArray();
        string Term(string field, string code) => options.Single(term => term.Text("category") == "coffee"
            && term.Text("field") == field && term.Text("code") == code).Text("id")!;
        var beans = new { grams = 250, format = Term("format", "whole_bean"), priceThb = "99.99", availability = "sold_out" };
        var ground = new { grams = 250, format = Term("format", "ground"), grind = Term("grind", "fine"),
            priceThb = "120.05", availability = "available" };
        Task<HttpResponseMessage> Save(int version, params object[] variants) =>
            owner.PutAsync(path, new Replacement(version, "B", new { }, variants));

        await Save(1, beans, ground).ExpectAsync(HttpStatusCode.OK);
        var saved = await owner.GetAsync(path);
        Assert.Equal("available", saved.Text("availability"));
        Assert.DoesNotContain("variants", saved.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));
        var packs = saved.GetProperty("variants").EnumerateArray();
        Assert.Equal([beans.format, ground.format], packs.Select(row => row.Text("format")));
        var whole = packs.Single(row => row.Text("format") == beans.format);
        var fine = packs.Single(row => row.Text("format") == ground.format);
        Assert.Equal("120.05", fine.Text("priceThb"));
        var grind = options.Single(term => term.Text("id") == ground.grind);
        await admin.PutAsync($"taxonomy/{ground.grind}", new { version = 1, label = grind.Text("label"), retired = true })
            .ExpectAsync(HttpStatusCode.OK);
        Assert.Equal(ground.grind, (await owner.GetAsync(path)).GetProperty("retiredTerms")[0].Text("id"));
        await Save(2, whole, ground).ExpectAsync(HttpStatusCode.BadRequest);
        var changed = new { id = fine.Text("id"), ground.grams, ground.format, ground.grind,
            priceThb = "131.01", availability = "coming_soon" };
        await Save(2, changed, whole).ExpectAsync(HttpStatusCode.OK);
        var summary = (await owner.GetAsync("products"))[0];
        Assert.Equal("coming_soon", summary.Text("availability"));
        var missing = summary.GetProperty("missing").EnumerateArray().Select(item => item.GetString()).ToArray();
        Assert.Contains("grind", missing);
        Assert.DoesNotContain("variants", missing);
        var edited = (await owner.GetAsync(path)).GetProperty("variants").EnumerateArray();
        Assert.Equal("131.01", edited.Single(row => row.Text("id") == changed.id).Text("priceThb"));
        Assert.Equal("99.99", edited.Single(row => row.Text("id") == whole.Text("id")).Text("priceThb"));
        await Save(3, whole).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal("sold_out", (await owner.GetAsync(path)).Text("availability"));
        await Save(4).ExpectAsync(HttpStatusCode.OK);
        var empty = await owner.GetAsync(path);
        Assert.Equal(JsonValueKind.Null, empty.GetProperty("availability").ValueKind);
        Assert.Contains("variants", empty.GetProperty("missing").EnumerateArray().Select(item => item.GetString()));
    }

    [Fact]
    public async Task InvalidPacksCannotReplaceExistingWorkOrImportAnotherDraftsVariant()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await ApproveAsync(admin, brand, owner);
        var create = new { category = "coffee", title = "A" };
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", create);
        var path = $"products/{draft.Text("id")}";
        var formats = (await admin.GetAsync("taxonomy?category=coffee&field=format")).EnumerateArray();
        var format = formats.Single(term => term.Text("code") == "whole_bean").Text("id");
        var ground = formats.Single(term => term.Text("code") == "ground").Text("id");
        var pack = new { grams = 100, format, availability = "available", priceThb = "50.00" };
        static object Edit(int version, params object[] variants) =>
            new Replacement(version, "A", new { }, variants);
        await owner.PutAsync(path, Edit(1, pack)).ExpectAsync(HttpStatusCode.OK);
        var original = await owner.GetAsync(path);
        var saved = original.GetProperty("variants")[0];
        var other = await owner.ExpectAsync(HttpStatusCode.Created, "products", create);
        await owner.PutAsync($"products/{other.Text("id")}", Edit(1, saved)).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PutAsync(path, Edit(2, saved, pack)).ExpectAsync(HttpStatusCode.Conflict, "variant_duplicate");
        await owner.PutAsync(path, new { version = 2, title = "A", description = "", claims = "", attributes = new { } })
            .ExpectAsync(HttpStatusCode.BadRequest);
        var next = pack with { grams = 200 };
        object[] invalid = [next with { grams = 0 }, next with { priceThb = "0.001" }, next with { format = ground },
            next with { availability = "published" }, new { next.grams, format, next.priceThb, next.availability, stock = 3 }];
        foreach (var row in invalid)
            await owner.PutAsync(path, Edit(2, pack, row)).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.True(JsonElement.DeepEquals(original, await owner.GetAsync(path)));
    }

    private static async Task<string[]> ApproveAllCategoriesAsync(AdminBrowser admin, Guid brand, AdminBrowser owner)
    {
        await owner.CompleteDraftAsync();
        var details = Details();
        string[] categories = ["coffee", "tea", "matcha", "craft_chocolate"];
        details["categories"] = categories;
        await owner.SaveDetailsAsync(details).ExpectAsync(HttpStatusCode.NoContent);
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        return categories;
    }

    private static async Task ApproveAsync(AdminBrowser admin, Guid brand, AdminBrowser owner)
    {
        await owner.CompleteDraftAsync();
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }
}
