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
        var (brand, _, owner) = await api.ApprovedSellerAsync(database, admin, email);
        return (brand, owner);
    }

    /// <summary>US-051-AC01 and US-051-AC06.</summary>
    [Fact]
    public async Task AVersionHoldsExactlyTheDraftThatWasSeenWithItsLabelsAtThatTime()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        var publish = product.Path + "/publish";
        Assert.True((await owner.GetAsync(product.Path)).GetProperty("canPublish").GetBoolean());

        await owner.PostAsync(publish, new { version = product.Version - 1 }).ExpectAsync(HttpStatusCode.Conflict, "product_changed");
        await owner.PostAsync(publish, new { version = product.Version, status = "published" }).ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(0, (await owner.GetAsync(product.Path + "/revisions")).GetArrayLength());

        var id = await owner.PublishListingAsync(product);
        var tag = Assert.Single((await admin.GetAsync("taxonomy?category=tea&field=tag")).EnumerateArray(),
            term => term.GetProperty("id").GetGuid() == product.Edit.Tags[0]);
        await admin.PutAsync($"taxonomy/{product.Edit.Tags[0]}", new { version = 1, label = "ชื่อใหม่", retired = false })
            .ExpectAsync(HttpStatusCode.OK);

        var draft = await owner.GetAsync(product.Path);
        var content = await owner.GetAsync($"{product.Path}/revisions/{id}");
        foreach (var field in (string[])["category", "title", "description", "claims", "notes", "attributes",
                     "primaryTaste", "imageIds", "coverImageId"])
            Assert.True(JsonElement.DeepEquals(draft.GetProperty(field), content.GetProperty(field)), field);
        var (drafted, pack) = (draft.GetProperty("variants")[0], Assert.Single(content.GetProperty("variants").EnumerateArray()));
        foreach (var field in drafted.EnumerateObject())
            Assert.True(JsonElement.DeepEquals(field.Value, pack.GetProperty(field.Name)), field.Name);
        Assert.Equal("Synthetic Coffee", content.Text("brandName"));
        var terms = content.GetProperty("terms").EnumerateArray().ToArray();
        Assert.Equal(product.Edit.Tastes.Order(), terms.Where(term => term.Text("field") == "taste")
            .Select(term => term.GetProperty("id").GetGuid()).Order());
        Assert.Equal(tag.Text("label"), Assert.Single(terms, term => term.Text("field") == "tag").Text("label"));

        var revision = content.GetProperty("revision");
        Assert.Equal((1, "review", "first_product"),
            (revision.GetProperty("number").GetInt32(), revision.Text("status"), revision.Text("reviewCause")));
        Assert.Equal(product.Version, draft.GetProperty("version").GetInt32());
        Assert.False(draft.GetProperty("canPublish").GetBoolean());
        Assert.True(JsonElement.DeepEquals(draft.GetProperty("review"), (await owner.GetAsync("products"))[0].GetProperty("review")));
        Assert.Equal([$"listing.published brand_user {brand} review"], await DatabaseFixture.QueryAsync(database.App,
            $"SELECT concat_ws(' ', action, actor_type, scope_id, changes->'status'->>'to') FROM audit.records WHERE target_id = '{id}'"));

        // Not even the login of the API can change what was published.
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

        using var refused = await owner.PostAsync(product.Path + "/publish", new { version = product.Version + 1 });

        var problem = await refused.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("listing_incomplete", problem.Text("code"));
        Assert.Equal(["description", "tag"], problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Order());
        Assert.False((await owner.GetAsync(product.Path)).GetProperty("canPublish").GetBoolean());
        Assert.Equal(0, (await owner.GetAsync(product.Path + "/revisions")).GetArrayLength());
    }

    /// <summary>US-051-AC01 and US-051-AC03. The second product shows that the brand is trusted after the first.</summary>
    [Fact]
    public async Task EditingChangesNothingUntilTheDraftIsPublishedAgain()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        await owner.PassedProductAsync(admin, brand);
        var product = await owner.CompleteProductAsync();
        var publish = product.Path + "/publish";
        var body = new { version = product.Version };

        // Two people publish at the same time. Only one version is made.
        var both = await Task.WhenAll(owner.PostAsync(publish, body), owner.PostAsync(publish, body));
        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], both.Select(row => row.StatusCode).Order());
        var refused = await both.Single(row => row.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
        Assert.Equal("listing_unchanged", refused.Text("code"));
        Assert.Equal(["1 published"], await StatesAsync(owner, product));
        var first = (await owner.GetAsync(product.Path)).GetProperty("review").Text("id");
        var content = await owner.GetAsync($"{product.Path}/revisions/{first}");

        await owner.DeleteAsync($"{product.Path}/images/{product.ImageId}?version={product.Version}").ExpectAsync(HttpStatusCode.OK);
        var image = (await owner.ExpectAsync(HttpStatusCode.OK, product.Path + "/images", ImageTests.Upload(product.Version + 1)))
            .GetProperty("imageId").GetGuid();
        await owner.PutAsync(product.Path,
                product.Edit with { Version = product.Version + 2, Title = "B", ImageIds = [image], CoverImageId = image })
            .ExpectAsync(HttpStatusCode.OK);
        Assert.True((await owner.GetAsync(product.Path)).GetProperty("canPublish").GetBoolean());
        Assert.True(JsonElement.DeepEquals(content, await owner.GetAsync($"{product.Path}/revisions/{first}")));

        await owner.PostAsync(publish, new { version = product.Version + 3 }).ExpectAsync(HttpStatusCode.Created);

        Assert.Equal(["2 published", "1 replaced"], await StatesAsync(owner, product));
        Assert.Equal("ชาตัวอย่าง", (await owner.GetAsync($"{product.Path}/revisions/{first}")).Text("title"));
        // Only the first product of the brand was news for operators.
        Assert.Equal(["1"], await DatabaseFixture.QueryAsync(database.App,
            "SELECT count(*)::text FROM catalogue.outbox_messages WHERE type = 'catalogue.listing_submitted.v1'"));
    }

    /// <summary>US-051-AC04. Neither a pause nor the end of the brand's approval keeps a product up.</summary>
    [Fact]
    public async Task ABrandCanAlwaysUnpublishWhatIsPublishedInReviewOrRefused()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        var refused = await owner.CompleteProductAsync();
        await owner.PostAsync(refused.Path + "/unpublish").ExpectAsync(HttpStatusCode.Conflict, "listing_not_published");
        var id = await owner.PublishListingAsync(refused);
        await admin.DecideListingAsync(Listings.ReviewPath(brand, refused), id, "refused", "Synthetic reason")
            .ExpectAsync(HttpStatusCode.NoContent);
        var inReview = await owner.CompleteProductAsync();
        await owner.PublishListingAsync(inReview);
        var (published, _) = await owner.PassedProductAsync(admin, brand);

        await owner.PostAsync(refused.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await owner.PostAsync(refused.Path + "/unpublish").ExpectAsync(HttpStatusCode.Conflict, "listing_not_published");
        await admin.PauseAsync("brand_onboarding", brand);
        await owner.PostAsync(inReview.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await admin.ReopenAsync("brand_onboarding", 2, brand);
        await admin.ExpectAsync(HttpStatusCode.NoContent, $"brands/{brand}/verification/withdraw", new { reason = "Synthetic reason" });
        await owner.PostAsync(published.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["unpublished", "unpublished", "unpublished"],
            await DatabaseFixture.QueryAsync(database.App, "SELECT status FROM catalogue.listing_revisions"));
        Assert.Equal([$"3 brand_user {brand}"], await DatabaseFixture.QueryAsync(database.App, """
            SELECT concat_ws(' ', count(*), actor_type, scope_id) FROM audit.records
            WHERE action = 'listing.unpublished' GROUP BY actor_type, scope_id
            """));
    }

    /// <summary>US-051-AC05.</summary>
    [Fact]
    public async Task OnlyAnApprovedBrandsOwnPeopleWithTheRightReachItsVersions()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = database.ApiWithFiles(server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, owner) = await SellerAsync(api, database, admin);
        var product = await owner.CompleteProductAsync();
        var publish = product.Path + "/publish";
        var body = new { version = product.Version };
        var (_, other) = await SellerAsync(api, database, admin, "other@example.test");
        const string email = "staff@example.test";
        var account = await api.EnrolledAsync(email, Area.Brand);
        await database.JoinBrandAsync(brand, email, "staff", BrandRights.ReportsRead);
        var staff = await api.SignedInAsync(account);

        await other.PostAsync(publish, body).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await staff.PostAsync(publish, body).ExpectAsync(HttpStatusCode.Forbidden);
        var id = await owner.PublishListingAsync(product);
        var revision = $"{product.Path}/revisions/{id}";
        string[] reads = [product.Path + "/revisions", revision, $"{revision}/images/{product.ImageId}"];
        foreach (var path in reads)
        {
            await other.RawGetAsync(path).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
            Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync(path));
            Assert.Equal(HttpStatusCode.Unauthorized, await api.Browser(Area.Brand).StatusAsync(path));
        }
        await other.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await staff.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.Forbidden);

        // A version is found only through its own product.
        var second = await owner.CompleteProductAsync();
        await owner.RawGetAsync($"{second.Path}/revisions/{id}").ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");

        await admin.PauseAsync("brand_onboarding", brand);
        await owner.PostAsync(second.Path + "/publish", new { version = second.Version }).ExpectAsync(HttpStatusCode.Forbidden);
        await admin.ReopenAsync("brand_onboarding", 2, brand);
        await DatabaseFixture.ExecuteAsync(database.App,
            $"UPDATE seller.approvals SET ended_at = now(), ended_by = approved_by, end_reason = 'Synthetic reason' WHERE brand_id = '{brand}'");
        await owner.PostAsync(second.Path + "/publish", new { version = second.Version })
            .ExpectAsync(HttpStatusCode.Forbidden, "product_scope_denied");
    }

    private static async Task<IEnumerable<string>> StatesAsync(AdminBrowser owner, CompleteProduct product) =>
        (await owner.GetAsync(product.Path + "/revisions")).EnumerateArray()
            .Select(row => $"{row.GetProperty("number").GetInt32()} {row.Text("status")}");
}
