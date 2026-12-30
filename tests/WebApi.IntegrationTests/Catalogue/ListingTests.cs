using System.Net;
using System.Text.Json;
using Npgsql;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Catalogue;

public sealed class ListingTests(DatabaseFixture server)
{
    private static async Task<(Guid Brand, AdminBrowser Owner)> SellerAsync(
        AdminApi api, TestDatabase database, AdminBrowser admin, string email = "owner@example.test")
    {
        var (brand, _, owner) = await api.BrandWithOwnerAsync(database, admin, email);
        await owner.CompleteDraftAsync();
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        return (brand, owner);
    }

    /// <summary>US-051-AC01, US-053-AC04.</summary>
    [Fact]
    public async Task ASubmittedVersionHoldsExactlyTheDraftThatWasSeenWithItsLabelsAtThatTime()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        var submit = product.Path + "/submit";
        Assert.True((await owner.GetAsync(product.Path)).GetProperty("canSubmit").GetBoolean());

        await owner.PostAsync(submit, new { version = product.Version - 1 }).ExpectAsync(HttpStatusCode.Conflict, "product_changed");
        await owner.PostAsync(submit, new { version = product.Version, status = "approved" }).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PostAsync(submit, new { version = product.Version, endsOn = "2027-01-01" }).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(0, (await owner.GetAsync(product.Path + "/revisions")).GetArrayLength());

        var id = await owner.SubmitListingAsync(product);
        var tag = Assert.Single((await admin.GetAsync("taxonomy?category=tea&field=tag")).EnumerateArray(),
            term => term.GetProperty("id").GetGuid() == product.Edit.Tags[0]);
        await admin.PutAsync($"taxonomy/{product.Edit.Tags[0]}", new { version = 1, label = "ชื่อใหม่", retired = false })
            .ExpectAsync(HttpStatusCode.OK);

        var draft = await owner.GetAsync(product.Path);
        var content = await owner.GetAsync($"{product.Path}/revisions/{id}");
        foreach (var field in (string[])["category", "title", "description", "claims", "notes", "attributes", "variants",
                     "primaryTaste", "imageIds", "coverImageId"])
            Assert.True(JsonElement.DeepEquals(draft.GetProperty(field), content.GetProperty(field)), field);
        Assert.Equal("Synthetic Coffee", content.Text("brandName"));
        var terms = content.GetProperty("terms").EnumerateArray().ToArray();
        Assert.Equal(product.Edit.Tastes.Order(), terms.Where(term => term.Text("field") == "taste")
            .Select(term => term.GetProperty("id").GetGuid()).Order());
        Assert.Equal(tag.Text("label"), Assert.Single(terms, term => term.Text("field") == "tag").Text("label"));

        var revision = content.GetProperty("revision");
        Assert.Equal((1, "submitted"), (revision.GetProperty("number").GetInt32(), revision.Text("status")));
        Assert.Equal(product.Version, draft.GetProperty("version").GetInt32());
        Assert.Equal("submitted", (await owner.GetAsync("products"))[0].Text("reviewStatus"));
        Assert.Equal([$"listing.submitted brand_user {brand}"], await DatabaseFixture.QueryAsync(database.App,
            $"SELECT concat_ws(' ', action, actor_type, scope_id) FROM audit.records WHERE target_id = '{id}'"));

        // Not even the login of the API can change what was submitted.
        foreach (var change in (string[])["UPDATE catalogue.revision_variants SET satang = 1", "DELETE FROM catalogue.revision_terms",
                     "DELETE FROM catalogue.revision_images", "DELETE FROM catalogue.listing_revisions"])
        {
            var denied = await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(database.App, change));
            Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, denied.SqlState);
        }
    }

    /// <summary>US-051-AC02.</summary>
    [Fact]
    public async Task AnIncompleteDraftIsRefusedWithEveryMissingPart()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (_, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        await owner.PutAsync(product.Path, product.Edit with { Description = "" }).ExpectAsync(HttpStatusCode.OK);
        await admin.PutAsync($"taxonomy/{product.Edit.Tags[0]}", new { version = 1, label = "เลิกใช้", retired = true })
            .ExpectAsync(HttpStatusCode.OK);

        using var refused = await owner.PostAsync(product.Path + "/submit", new { version = product.Version + 1 });

        var problem = await refused.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("listing_incomplete", problem.Text("code"));
        Assert.Equal(["description", "tag"], problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Order());
        Assert.False((await owner.GetAsync(product.Path)).GetProperty("canSubmit").GetBoolean());
        Assert.Equal(0, (await owner.GetAsync(product.Path + "/revisions")).GetArrayLength());
    }

    /// <summary>US-051-AC03 and US-051-AC04.</summary>
    [Fact]
    public async Task TheDraftIsLockedWhileAVersionWaitsAndOpensAgainAfterARecall()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (_, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        var submit = product.Path + "/submit";
        var body = new { version = product.Version };

        // Two people submit at the same time. Only one version is made.
        var both = await Task.WhenAll(owner.PostAsync(submit, body), owner.PostAsync(submit, body));
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], both.Select(row => row.StatusCode).Order());
        var waiting = await owner.GetAsync(product.Path);
        Assert.False(waiting.GetProperty("canEdit").GetBoolean());
        var first = waiting.GetProperty("review").Text("id");
        var content = await owner.GetAsync($"{product.Path}/revisions/{first}");

        var image = $"{product.Path}/images/{product.ImageId}?version={product.Version}";
        await owner.PutAsync(product.Path, product.Edit with { Title = "B" }).ExpectAsync(HttpStatusCode.Conflict, "listing_waiting");
        await owner.PostAsync(product.Path + "/images", ImageTests.Upload(product.Version))
            .ExpectAsync(HttpStatusCode.Conflict, "listing_waiting");
        await owner.DeleteAsync(image).ExpectAsync(HttpStatusCode.Conflict, "listing_waiting");
        Assert.True(JsonElement.DeepEquals(waiting, await owner.GetAsync(product.Path)));
        Assert.True(JsonElement.DeepEquals(content, await owner.GetAsync($"{product.Path}/revisions/{first}")));

        var recall = $"{product.Path}/revisions/{first}/recall";
        await owner.PostAsync(recall).ExpectAsync(HttpStatusCode.NoContent);
        await owner.PostAsync(recall).ExpectAsync(HttpStatusCode.Conflict, "listing_not_waiting");
        await owner.PutAsync(product.Path, product.Edit with { Title = "B" }).ExpectAsync(HttpStatusCode.OK);
        await owner.PostAsync(submit, new { version = product.Version + 1 }).ExpectAsync(HttpStatusCode.Created);

        Assert.Equal(["2 submitted", "1 recalled"], (await owner.GetAsync(product.Path + "/revisions")).EnumerateArray()
            .Select(row => $"{row.GetProperty("number").GetInt32()} {row.Text("status")}"));
        Assert.Equal("ชาตัวอย่าง", (await owner.GetAsync($"{product.Path}/revisions/{first}")).Text("title"));
        Assert.Equal(["listing.recalled", "listing.submitted"], await DatabaseFixture.QueryAsync(database.App,
            $"SELECT action FROM audit.records WHERE target_id = '{first}' ORDER BY action"));
    }

    /// <summary>US-051-AC05 and US-051-AC06.</summary>
    [Fact]
    public async Task OnlyAnApprovedBrandsOwnPeopleWithTheRightReachItsVersions()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        var submit = product.Path + "/submit";
        var body = new { version = product.Version };
        var (_, other) = await SellerAsync(api, database, admin, "other@example.test");
        const string email = "staff@example.test";
        var account = await api.EnrolledAsync(email, Area.Brand);
        await database.JoinBrandAsync(brand, email, "staff", BrandRights.ReportsRead);
        var staff = await api.SignedInAsync(account);

        await other.PostAsync(submit, body).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await staff.PostAsync(submit, body).ExpectAsync(HttpStatusCode.Forbidden);
        var id = await owner.SubmitListingAsync(product);
        var revision = $"{product.Path}/revisions/{id}";
        string[] reads = [product.Path + "/revisions", revision, $"{revision}/images/{product.ImageId}"];
        foreach (var path in reads)
        {
            await other.RawGetAsync(path).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
            Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync(path));
            Assert.Equal(HttpStatusCode.Unauthorized, await api.Browser(Area.Brand).StatusAsync(path));
        }
        await other.PostAsync(revision + "/recall").ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await staff.PostAsync(revision + "/recall").ExpectAsync(HttpStatusCode.Forbidden);

        // A version is found only through its own product.
        var second = await owner.CompleteProductAsync();
        await owner.RawGetAsync($"{second.Path}/revisions/{id}").ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        await owner.PostAsync($"{second.Path}/revisions/{id}/recall").ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");

        await admin.PauseAsync("brand_onboarding", brand);
        await owner.PostAsync(second.Path + "/submit", new { version = second.Version }).ExpectAsync(HttpStatusCode.Forbidden);
        await admin.ReopenAsync("brand_onboarding", 2, brand);
        await DatabaseFixture.ExecuteAsync(database.App,
            $"UPDATE seller.approvals SET ended_at = now(), ended_by = approved_by, end_reason = 'Synthetic reason' WHERE brand_id = '{brand}'");
        await owner.PostAsync(second.Path + "/submit", new { version = second.Version })
            .ExpectAsync(HttpStatusCode.Forbidden, "product_scope_denied");
        await owner.PostAsync(revision + "/recall").ExpectAsync(HttpStatusCode.Forbidden, "product_scope_denied");
    }
}
