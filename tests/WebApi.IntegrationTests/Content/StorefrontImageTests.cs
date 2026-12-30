using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>The image library of a brand, through the API. No test runs the worker that deletes the files.</summary>
public sealed class StorefrontImageTests(DatabaseFixture server) : DatabaseTest(server)
{
    private const string Images = "storefront/images";

    private readonly DatabaseFixture _server = server;

    /// <summary>US-021-AC01 and US-021-AC07.</summary>
    [Fact]
    public async Task AnImageCanBeUsedAndIsRemovedOnlyWhenTheDraftNoLongerUsesIt()
    {
        var cms = await _server.GetCmsAsync();
        await using var api = Database.ApiWithFiles(_server, configure: builder => UseCms(builder, cms));
        var (_, _, owner) = await SellerAsync(api);
        var (logo, other) = (await AddAsync(owner), await AddAsync(owner));

        using (var opened = await owner.RawGetAsync($"{Images}/{logo}"))
        {
            Assert.Equal(ImageTests.Png, await opened.Content.ReadAsByteArrayAsync(CancellationToken));
            Assert.Equal("image/png", opened.Content.Headers.ContentType?.ToString());
            Assert.True(opened.Headers.CacheControl?.NoStore);
            Assert.Equal("nosniff", Assert.Single(opened.Headers.GetValues("X-Content-Type-Options")));
        }

        await SaveAsync(owner, 0, WithLogo(logo));
        Assert.Equal([(logo, true), (other, false)], await LibraryAsync(owner));
        await owner.DeleteAsync($"{Images}/{logo}").ExpectAsync(HttpStatusCode.Conflict, "image_in_use");

        await SaveAsync(owner, 1, StorefrontTests.Content("stone"));
        await owner.DeleteAsync($"{Images}/{logo}").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([(other, false)], await LibraryAsync(owner));
        await owner.RawGetAsync($"{Images}/{logo}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        await owner.DeleteAsync($"{Images}/{logo}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        Assert.Equal([logo.ToString()], await RemovalsAsync());
        Assert.Equal(["storefront.image_added", "storefront.image_added", "storefront.image_removed"],
            await QueryAsync("SELECT action FROM audit.records WHERE action LIKE 'storefront.image_%' ORDER BY action"));
    }

    /// <summary>US-021-AC04 and US-022-AC03.</summary>
    [Fact]
    public async Task ForeignUnknownAndRemovedImagesGetTheSameAnswer()
    {
        var cms = await _server.GetCmsAsync();
        await using var api = Database.ApiWithFiles(_server, configure: builder => UseCms(builder, cms));
        var (_, administrator, owner) = await SellerAsync(api);
        var (otherBrand, _, stranger) = await api.BrandWithOwnerAsync(Database, administrator, "stranger@example.test");
        await stranger.CompleteDraftAsync();
        await stranger.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await administrator.DecideAsync(otherBrand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        var foreign = await AddAsync(stranger);
        var removed = await AddAsync(owner);
        await owner.DeleteAsync($"{Images}/{removed}").ExpectAsync(HttpStatusCode.NoContent);

        foreach (var image in (Guid[])[foreign, removed, Guid.CreateVersion7()])
        {
            var story = StorefrontTests.Content("cream", new JsonObject
            {
                ["id"] = Guid.CreateVersion7(), ["type"] = "story", ["schemaVersion"] = 1, ["heading"] = "หัวข้อ",
                ["text"] = "ข้อความ", ["imageId"] = image, ["imageAlt"] = "ภาพ"
            });
            foreach (var (content, field) in new[] { (WithLogo(image), "theme.logoImageId"), (story, "blocks[0].imageId") })
            {
                using var refused = await PutAsync(owner, 0, content);
                var problem = await refused.ExpectAsync(HttpStatusCode.BadRequest);
                Assert.Equal("image_unknown", problem.GetProperty("errors").GetProperty(field)[0].Text("code"));
            }

            await owner.RawGetAsync($"{Images}/{image}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
            await owner.DeleteAsync($"{Images}/{image}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        }

        Assert.Equal(0, (await owner.GetAsync("storefront")).GetProperty("version").GetInt32());
        Assert.Equal([(foreign, false)], await LibraryAsync(stranger));
    }

    /// <summary>US-021-AC07.</summary>
    [Fact]
    public async Task ARefusedUploadLeavesTheLibraryUnchanged()
    {
        await using var api = Database.ApiWithFiles(_server);
        var (brand, _, owner) = await SellerAsync(api);

        await RefusedAsync(Upload(rights: false), "rightsConfirmed", "rights_required");
        await RefusedAsync(Upload(Verifications.PdfWith("text"), Verifications.Pdf), "file", "image_invalid");
        await RefusedAsync(Upload(ImageTests.Png[..8]), "file", "image_invalid");
        Assert.Empty(await QueryAsync("SELECT id::text FROM content.images"));

        // An upload that has not finished takes a place too.
        await DatabaseFixture.ExecuteAsync(Database.App, $"""
            INSERT INTO content.images (brand_id, id, object_key, content_type, rights_confirmed_by, rights_confirmed_at, state)
            SELECT '{brand}', gen_random_uuid(), md5(n::text), 'image/png', gen_random_uuid(), now(),
                CASE n WHEN 1 THEN 'Pending' WHEN 2 THEN 'Removed' ELSE 'Active' END
            FROM generate_series(1, 30) AS n
            """);
        await AddAsync(owner);
        await owner.PostAsync(Images, Upload()).ExpectAsync(HttpStatusCode.Conflict, "image_limit");
        Assert.Equal(29, (await LibraryAsync(owner)).Count);

        async Task RefusedAsync(MultipartFormDataContent form, string field, string code)
        {
            using var response = await owner.PostAsync(Images, form);
            var problem = await response.ExpectAsync(HttpStatusCode.BadRequest);
            Assert.Equal(code, problem.GetProperty("errors").GetProperty(field)[0].Text("code"));
        }
    }

    [Fact]
    public async Task LosingTheRightDuringAnUploadKeepsTheImageOut()
    {
        await using var storage = Database.ApiWithFiles(_server);
        var store = new ImageTests.DelayedStore(
            storage.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.StorefrontImages)) { Delay = true };
        await using var api = Database.ApiWithFiles(_server, configure: builder => builder.ConfigureTestServices(services =>
            services.AddKeyedSingleton<IPrivateFileStore>(PrivateFileExtensions.StorefrontImages, store)));
        var (brand, _, owner) = await SellerAsync(api);
        var account = await api.EnrolledAsync("editor@example.test", Area.Brand);
        await Database.JoinBrandAsync(brand, "editor@example.test", "staff", BrandRights.StorefrontManage);
        var editor = await api.SignedInAsync(account);

        var pending = editor.PostAsync(Images, Upload());
        await store.WaitAsync();
        await DatabaseFixture.ExecuteAsync(Database.App,
            $"DELETE FROM seller.membership_rights WHERE \"right\" = '{BrandRights.StorefrontManage}'");
        store.Release();

        await pending.ExpectAsync(HttpStatusCode.Forbidden, "storefront_scope_denied");
        Assert.Empty(await LibraryAsync(owner));
        Assert.Single(await RemovalsAsync());
    }

    /// <summary>The bucket must be known to differ from both others.</summary>
    [Theory]
    [InlineData("evidence")]
    [InlineData("product-images")]
    public async Task ABucketThatHoldsOtherFilesIsNotUsed(string bucket)
    {
        await using var api = Database.ApiWithFiles(_server, configure: builder => builder.UseSetting("StorefrontImages:Bucket", bucket));
        var (_, _, owner) = await SellerAsync(api);

        await owner.PostAsync(Images, Upload()).ExpectAsync(HttpStatusCode.ServiceUnavailable, "files_unavailable");

        Assert.Empty(await LibraryAsync(owner));
    }

    /// <summary>No route can request a version yet, so the test records one.</summary>
    [Fact]
    public async Task TheFileOfAnImageInARequestedVersionIsKept()
    {
        var cms = await _server.GetCmsAsync();
        await using var api = Database.ApiWithFiles(_server, configure: builder => UseCms(builder, cms));
        var (_, _, owner) = await SellerAsync(api);
        var image = await AddAsync(owner);
        await SaveAsync(owner, 0, WithLogo(image));
        await DatabaseFixture.ExecuteAsync(Database.App, """
            INSERT INTO content.publications (brand_id, id, version_id, generation, status, requested_by, requested_at)
            SELECT brand_id, gen_random_uuid(), id, 1, 'pending', saved_by, now() FROM content.storefront_versions
            """);
        await SaveAsync(owner, 1, StorefrontTests.Content("stone"));

        await owner.DeleteAsync($"{Images}/{image}").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Empty(await LibraryAsync(owner));
        await owner.RawGetAsync($"{Images}/{image}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        Assert.Empty(await RemovalsAsync());
    }

    private async Task<(Guid Brand, AdminBrowser Administrator, AdminBrowser Owner)> SellerAsync(AdminApi api)
    {
        var administrator = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.ApprovedSellerAsync(Database, administrator);
        return (brand, administrator, owner);
    }

    internal static MultipartFormDataContent Upload(byte[]? bytes = null, string type = "image/png", bool rights = true)
    {
        var file = new ByteArrayContent(bytes ?? ImageTests.Png);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent { { file, "file", "synthetic.png" }, { new StringContent(rights ? "true" : "false"), "rightsConfirmed" } };
    }

    internal static async Task<Guid> AddAsync(AdminBrowser browser) =>
        (await browser.ExpectAsync(HttpStatusCode.Created, Images, Upload())).GetProperty("id").GetGuid();

    private static async Task<IReadOnlyList<(Guid Id, bool InUse)>> LibraryAsync(AdminBrowser browser) =>
        [.. (await browser.GetAsync(Images)).GetProperty("images").EnumerateArray()
            .Select(image => (image.GetProperty("id").GetGuid(), image.GetProperty("inUse").GetBoolean()))];

    internal static JsonObject WithLogo(Guid image)
    {
        var content = StorefrontTests.Content("cream");
        content["theme"] = new JsonObject { ["palette"] = "cream", ["logoImageId"] = image };
        return content;
    }

    /// <summary>The images whose files the worker will delete.</summary>
    private Task<IReadOnlyList<string>> RemovalsAsync() =>
        QueryAsync("SELECT aggregate_id::text FROM content.outbox_messages WHERE type = 'content.image_removed.v1'");

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
