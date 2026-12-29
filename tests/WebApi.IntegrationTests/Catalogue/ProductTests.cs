using System.Net;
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
    [Fact]
    public async Task AnOwnerCanResumeAndCompleteTheAttributesOfEachApprovedCategory()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, "owner@example.test");
        await owner.CompleteDraftAsync();
        var details = Details();
        string[] categories = ["coffee", "tea", "matcha", "craft_chocolate"];
        details["categories"] = categories;
        await owner.SaveDetailsAsync(details).ExpectAsync(HttpStatusCode.NoContent);
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);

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
            var edit = new { version = 1, title = "สินค้า", description = "รายละเอียด", claims = "Synthetic", attributes };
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
            owner.PutAsync(path, new { version, title = "B", description = "", claims = "", attributes });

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
        var edit = new { version = 1, title = "B", description = "", claims = "", attributes = new { } };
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

    private static async Task ApproveAsync(AdminBrowser admin, Guid brand, AdminBrowser owner)
    {
        await owner.CompleteDraftAsync();
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }
}
