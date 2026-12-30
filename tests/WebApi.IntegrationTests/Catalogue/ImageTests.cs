using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Catalogue;

public sealed class ImageTests(DatabaseFixture server) : OutboxTest(server)
{
    private readonly DatabaseFixture _server = server;
    internal static readonly byte[] Png = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAAAAAA6fptVAAAACklEQVR4nGNgAAAAAgABSK+kcQAAAABJRU5ErkJggg==");

    private async Task<AdminBrowser> OwnerAsync(AdminApi api, AdminBrowser admin, string email)
    {
        var (brand, _, owner) = await api.BrandWithOwnerAsync(Database, admin, email);
        await owner.CompleteDraftAsync();
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        return owner;
    }

    private static async Task<string> DraftAsync(AdminBrowser owner)
    {
        var draft = await owner.ExpectAsync(HttpStatusCode.Created, "products", new { category = "tea", title = "A" });
        return $"products/{draft.GetProperty("id").GetGuid()}";
    }

    internal static MultipartFormDataContent Upload(int version, bool rights = true, byte[]? bytes = null,
        string type = "image/png")
    {
        var file = new ByteArrayContent(bytes ?? Png);
        file.Headers.ContentType = new MediaTypeHeaderValue(type);
        return new MultipartFormDataContent
        {
            { file, "file", "synthetic.png" },
            { new StringContent(version.ToString(CultureInfo.InvariantCulture)), "version" },
            { new StringContent(rights ? "true" : "false"), "rightsConfirmed" }
        };
    }

    [Fact]
    public async Task ImagesArePrivateAndRemainOrderedWhenTheCoverIsRemoved()
    {
        await using var api = Database.ApiWithFiles(_server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var other = await OwnerAsync(api, admin, "other@example.test");
        var path = await DraftAsync(owner);
        var images = path + "/images";
        var first = await owner.ExpectAsync(HttpStatusCode.OK, images, Upload(1));
        var id = first.GetProperty("imageId").GetGuid();
        Assert.Equal(id, first.GetProperty("coverImageId").GetGuid());
        var second = (await owner.ExpectAsync(HttpStatusCode.OK, images, Upload(2))).GetProperty("imageId").GetGuid();
        var third = (await owner.ExpectAsync(HttpStatusCode.OK, images, Upload(3))).GetProperty("imageId").GetGuid();
        var item = $"{images}/{second}";
        await other.RawGetAsync(item).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await other.DeleteAsync(item + "?version=4").ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        await other.PostAsync(images, Upload(4)).ExpectAsync(HttpStatusCode.NotFound, "product_unknown");
        using var response = await owner.RawGetAsync(item);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        Assert.Equal(Png, await response.Content.ReadAsByteArrayAsync(CancellationToken));

        static ProductTests.Replacement Edit(Guid cover, params Guid[] imageIds) =>
            new(4, "A", new { }, []) { ImageIds = imageIds, CoverImageId = cover };
        await owner.PutAsync(path, Edit(second, id, second)).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PutAsync(path, Edit(Guid.NewGuid(), third, second, id)).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PutAsync(path, Edit(second, third, second, id)).ExpectAsync(HttpStatusCode.OK);
        var saved = await owner.GetAsync(path);
        Assert.Equal(second, saved.GetProperty("coverImageId").GetGuid());
        Assert.DoesNotContain("images", saved.GetProperty("missing").EnumerateArray().Select(row => row.GetString()));
        await owner.DeleteAsync(item + "?version=4").ExpectAsync(HttpStatusCode.Conflict);
        await owner.DeleteAsync(item + "?version=5").ExpectAsync(HttpStatusCode.OK);
        await owner.RawGetAsync(item).ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        var remaining = await owner.GetAsync(path);
        Assert.Equal([third, id], remaining.GetProperty("imageIds").EnumerateArray().Select(row => row.GetGuid()));
        Assert.Equal(third, remaining.GetProperty("coverImageId").GetGuid());
        Assert.Equal(6, remaining.GetProperty("version").GetInt32());

        var key = await ScalarAsync($"SELECT object_key FROM catalogue.images WHERE id = '{second}'");
        var store = api.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.ProductImages);
        Assert.True((await api.Services.GetRequiredService<IPrivateFileStore>().OpenAsync(key, CancellationToken)).IsFailure);
        await using (var content = await OpenStoredAsync(store, key))
            Assert.True(content.CanRead);
        await DrainAsync();
        Assert.True((await store.OpenAsync(key, CancellationToken)).IsFailure);
        Assert.Equal(HttpStatusCode.OK, await owner.StatusAsync($"{images}/{third}"));
    }

    private static async Task<Stream> OpenStoredAsync(IPrivateFileStore store, string key)
    {
        Assert.True((await store.OpenAsync(key, CancellationToken)).TryGetValue(out var content));
        return content;
    }

    private async Task DrainAsync()
    {
        await using var worker = BuildWorker(configure: builder => builder.Configuration.AddInMemoryCollection(_server.FileSettings));
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 1::text WHERE NOT EXISTS (SELECT FROM catalogue.outbox_messages WHERE processed_at IS NULL AND (type = 'catalogue.image_removed.v1' OR next_attempt_at <= now()))");
        await worker.StopAsync(CancellationToken);
    }

    [Fact]
    public async Task LosingProductRightsDuringUploadPreventsAttachment()
    {
        await using var storage = Database.ApiWithFiles(_server);
        var store = new DelayedStore(storage.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.ProductImages)) { Delay = true };
        await using var api = WithStore(store);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.BrandWithOwnerAsync(Database, admin, "owner@example.test");
        await owner.CompleteDraftAsync();
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        const string email = "staff@example.test";
        var account = await api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(brand, email, "staff", BrandRights.ProductsManage);
        var staff = await api.SignedInAsync(account);
        var path = await DraftAsync(staff);
        var pending = staff.PostAsync(path + "/images", Upload(1));
        var key = await store.WaitAsync();
        var member = (await owner.GetAsync("team")).GetProperty("members").EnumerateArray()
            .Single(item => item.Text("email") == email);
        await owner.PutAsync($"team/members/{member.Text("id")}/rights",
            new { version = member.GetProperty("version").GetInt32(), rights = new[] { BrandRights.ReportsRead } })
            .ExpectAsync(HttpStatusCode.NoContent);
        store.Release();
        await pending.ExpectAsync(HttpStatusCode.Forbidden);
        Assert.Empty((await owner.GetAsync(path)).GetProperty("imageIds").EnumerateArray());
        await DrainAsync();
        Assert.True((await store.OpenAsync(key, CancellationToken)).IsFailure);
    }

    [Fact]
    public async Task PendingUploadTakesTheLastSlotAndCannotOverwriteANewerVersion()
    {
        await using var storage = Database.ApiWithFiles(_server);
        var store = new DelayedStore(storage.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.ProductImages));
        await using var api = WithStore(store);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var path = await DraftAsync(owner);
        var images = path + "/images";
        var ids = new List<Guid>();
        for (var version = 1; version <= 9; version++)
        {
            var uploaded = await owner.ExpectAsync(HttpStatusCode.OK, images, Upload(version));
            ids.Add(uploaded.GetProperty("imageId").GetGuid());
        }
        store.Delay = true;
        var pending = owner.PostAsync(images, Upload(10));
        var key = await store.WaitAsync();
        await owner.PostAsync(images, Upload(10)).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PutAsync(path, new ProductTests.Replacement(10, "updated", new { }, [])
            { ImageIds = [.. ids], CoverImageId = ids[0] }).ExpectAsync(HttpStatusCode.OK);
        store.Release();
        await pending.ExpectAsync(HttpStatusCode.Conflict, "product_changed");
        var draft = await owner.GetAsync(path);
        Assert.Equal(11, draft.GetProperty("version").GetInt32());
        Assert.Equal(9, draft.GetProperty("imageIds").GetArrayLength());
        await DrainAsync();
        Assert.True((await store.OpenAsync(key, CancellationToken)).IsFailure);
    }

    [Fact]
    public async Task RestartedWorkerDeletesAnObjectThatArrivesAfterReservationExpiry()
    {
        await using var storage = Database.ApiWithFiles(_server);
        var store = new DelayedStore(storage.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.ProductImages))
        {
            Delay = true
        };
        await using var api = WithStore(store);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var path = await DraftAsync(owner);
        var pending = owner.PostAsync(path + "/images", Upload(1));
        var key = await store.WaitAsync();
        Assert.Equal("Pending", await ScalarAsync("SELECT state FROM catalogue.images"));
        await ExecuteAsync("UPDATE catalogue.outbox_messages SET next_attempt_at = now()");
        await DrainAsync();
        Assert.Equal("Removed", await ScalarAsync("SELECT state FROM catalogue.images"));
        store.Release();
        await pending.ExpectAsync(HttpStatusCode.Conflict, "product_changed");
        await using (var content = await OpenStoredAsync(store, key))
            Assert.True(content.CanRead);
        await DrainAsync();
        Assert.True((await store.OpenAsync(key, CancellationToken)).IsFailure);
        Assert.Equal(1, (await owner.GetAsync(path)).GetProperty("version").GetInt32());
    }

    /// <summary>R1-FS07 section 4.3.</summary>
    [Fact]
    public async Task ASubmittedImageOutlivesItsRemovalFromTheDraftAndTheEndOfItsReservation()
    {
        await using var api = Database.ApiWithFiles(_server);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var product = await owner.CompleteProductAsync();
        var revision = await owner.SubmitListingAsync(product);
        await owner.PostAsync($"{product.Path}/revisions/{revision}/recall").ExpectAsync(HttpStatusCode.NoContent);
        await owner.DeleteAsync($"{product.Path}/images/{product.ImageId}?version={product.Version}")
            .ExpectAsync(HttpStatusCode.OK);

        await ExecuteAsync("UPDATE catalogue.outbox_messages SET next_attempt_at = now()");
        await DrainAsync();

        await owner.RawGetAsync($"{product.Path}/images/{product.ImageId}")
            .ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        using var kept = await owner.RawGetAsync($"{product.Path}/revisions/{revision}/images/{product.ImageId}");
        Assert.Equal(Png, await kept.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.True(kept.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task AnUploadThatFinishesAfterSubmissionIsRefusedAndItsFileRemoved()
    {
        await using var storage = Database.ApiWithFiles(_server);
        var store = new DelayedStore(storage.Services.GetRequiredKeyedService<IPrivateFileStore>(PrivateFileExtensions.ProductImages));
        await using var api = WithStore(store);
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var product = await owner.CompleteProductAsync();
        store.Delay = true;
        var pending = owner.PostAsync(product.Path + "/images", Upload(product.Version));
        var key = await store.WaitAsync();

        await owner.SubmitListingAsync(product);
        store.Release();

        await pending.ExpectAsync(HttpStatusCode.Conflict, "listing_waiting");
        Assert.Equal(product.ImageId, Assert.Single((await owner.GetAsync(product.Path)).GetProperty("imageIds").EnumerateArray()).GetGuid());
        await DrainAsync();
        Assert.True((await store.OpenAsync(key, CancellationToken)).IsFailure);
    }

    private AdminApi WithStore(DelayedStore store) =>
        Database.ApiWithFiles(_server, configure: builder => builder.ConfigureTestServices(services =>
            services.AddKeyedSingleton<IPrivateFileStore>(PrivateFileExtensions.ProductImages, store)));

    internal sealed class DelayedStore(IPrivateFileStore files) : IPrivateFileStore
    {
        private readonly TaskCompletionSource<string> _waiting = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool Delay { get; set; }
        public Task<string> WaitAsync() => _waiting.Task.WaitAsync(TimeSpan.FromSeconds(20), CancellationToken);
        public void Release() => _released.TrySetResult();

        public async Task<Result> PutAsync(string key, PrivateFile file, CancellationToken cancellationToken)
        {
            if (Delay)
            {
                _waiting.TrySetResult(key);
                await _released.Task.WaitAsync(cancellationToken);
            }
            return await files.PutAsync(key, file, cancellationToken);
        }

        public Task<Result<Stream>> OpenAsync(string key, CancellationToken cancellationToken) =>
            files.OpenAsync(key, cancellationToken);

        public Task<Result> DeleteAsync(string key, CancellationToken cancellationToken) =>
            files.DeleteAsync(key, cancellationToken);
    }

    [Theory]
    [InlineData("evidence")]
    [InlineData("")]
    public async Task InvalidImagesOrUnsafeStorageNeverAttach(string bucket)
    {
        await using var api = Database.ApiWithFiles(_server, configure: builder => builder.UseSetting("ProductImages:Bucket", bucket));
        var admin = await api.SignedInAsync(await api.EnrolledAsync());
        var owner = await OwnerAsync(api, admin, "owner@example.test");
        var path = await DraftAsync(owner);
        var images = path + "/images";
        await owner.PostAsync(images, null).ExpectAsync(HttpStatusCode.BadRequest);
        var untyped = new ByteArrayContent(Png);
        Assert.Null(untyped.Headers.ContentType);
        using var refused = await owner.PostAsync(images, untyped);
        var problem = await refused.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("image_invalid", problem.GetProperty("errors").GetProperty("file")[0].Text("code"));
        await owner.PostAsync(images, Upload(1, false)).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PostAsync(images, Upload(1, bytes: Png[..8])).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PostAsync(images, Upload(1, type: "image/jpeg")).ExpectAsync(HttpStatusCode.BadRequest);
        await owner.PostAsync(images, Upload(1, bytes: new byte[PrivateFile.MaxSize + 1])).ExpectAsync(HttpStatusCode.RequestEntityTooLarge);
        await owner.PostAsync(images, Upload(1)).ExpectAsync(HttpStatusCode.ServiceUnavailable, "files_unavailable");
        var draft = await owner.GetAsync(path);
        Assert.Equal(1, draft.GetProperty("version").GetInt32());
        Assert.Empty(draft.GetProperty("imageIds").EnumerateArray());
        Assert.Equal("Removed", await ScalarAsync("SELECT state FROM catalogue.images"));
        Assert.Equal("1", await ScalarAsync("SELECT count(*)::text FROM catalogue.outbox_messages WHERE type = 'catalogue.image_removed.v1'"));
    }
}
