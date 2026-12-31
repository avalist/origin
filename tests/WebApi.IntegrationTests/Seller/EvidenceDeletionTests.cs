using System.Net;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Results;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Outbox;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>TF-08-TC05: the real worker deletes the objects of removed files from the real storage.</summary>
public sealed class EvidenceDeletionTests(DatabaseFixture server) : OutboxTest(server)
{
    private const string AllDone = "SELECT 'done' WHERE NOT EXISTS (SELECT 1 FROM seller.outbox_messages WHERE processed_at IS NULL AND type <> 'seller.brand_inactivity_check.v1')";
    private readonly DatabaseFixture _server = server;

    [Fact]
    public async Task RemovingAFileDeletesItsObjectAlsoWhenAnEarlierAttemptAlreadyDid()
    {
        await using var api = Database.ApiWithFiles(_server);
        var owner = await OwnerWithDraftAsync(api);
        var (file, deletedBefore) = (await owner.UploadedAsync("identity"), await owner.UploadedAsync("premises"));
        var (key, otherKey) = (await KeyAsync(file), await KeyAsync(deletedBefore));
        Assert.True(await IsStoredAsync(api, key));

        await owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NoContent);
        await owner.DeleteAsync($"{Draft}/files/{deletedBefore}").ExpectAsync(HttpStatusCode.NoContent);
        await owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        Assert.Equal(HttpStatusCode.NotFound, await owner.StatusAsync($"verification/files/{file}"));
        // As if a worker had died between deleting the object and recording it.
        Assert.True((await Store(api).DeleteAsync(otherKey, CancellationToken)).IsSuccess);

        await using var worker = FileWorker();
        await worker.StartAsync(CancellationToken);
        await UntilAsync(AllDone);
        await worker.StopAsync(CancellationToken);

        Assert.False(await IsStoredAsync(api, key));
        Assert.Equal("2 1", await ScalarAsync("SELECT concat_ws(' ', count(*), max(attempts)) FROM seller.outbox_messages WHERE type <> 'seller.brand_inactivity_check.v1'"));
        Assert.Equal("2", await ScalarAsync("SELECT count(*)::text FROM audit.records WHERE action = 'evidence.removed'"));
    }

    /// <summary>The API stores the object after the file was removed, and never gets to say so.</summary>
    [Fact]
    public async Task AFileRemovedDuringAnUploadIsDeletedOnlyOnceTheUploadMustBeOver()
    {
        using var store = new PausedStore();
        await using var api = Database.ApiWithFiles(_server, configure: builder => builder.ConfigureTestServices(services =>
        {
            var real = services.Single(service => !service.IsKeyedService && service.ServiceType == typeof(IPrivateFileStore));
            services.AddSingleton<IPrivateFileStore>(provider => store.Over(
                (IPrivateFileStore)ActivatorUtilities.CreateInstance(provider, real.ImplementationType!)));
        }));
        var owner = await OwnerWithDraftAsync(api);

        var upload = owner.UploadAsync("identity", PdfWith("Synthetic"));
        await store.Stored.WaitAsync(TimeSpan.FromSeconds(20), CancellationToken);
        var file = Guid.Parse(await ScalarAsync("SELECT id::text FROM seller.evidence_files WHERE state = 'uploading'"));
        var key = await KeyAsync(file);
        await owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NoContent);

        // The retries are slow enough to leave attempts for after the change of the time.
        await using var worker = FileWorker(new WorkerSettings { RetryDelay = TimeSpan.FromSeconds(1) });
        await worker.StartAsync(CancellationToken);
        await UntilAsync("SELECT 'waits' FROM seller.outbox_messages WHERE error_code = 'upload_running' AND attempts >= 2");
        Assert.True(await IsStoredAsync(api, key));

        await ExecuteAsync("UPDATE seller.evidence_files SET created_at = now() - interval '5 minutes'");
        await UntilAsync(AllDone);
        Assert.False(await IsStoredAsync(api, key));

        // An API that was not killed finds the removal, and asks for the deletion again.
        store.Release();
        await upload.ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await UntilAsync(AllDone);
        await worker.StopAsync(CancellationToken);
        Assert.Equal("2", await ScalarAsync("SELECT count(processed_at)::text FROM seller.outbox_messages"));
        Assert.Equal("removed", await ScalarAsync("SELECT concat_ws(' ', state, stored_at) FROM seller.evidence_files"));
    }

    [Fact]
    public async Task AnUploadThatStorageRefusesStaysVisibleAndCanBeRemoved()
    {
        // Nothing listens on port 1.
        await using var api = Database.ApiWithFiles(_server, configure: builder => builder.UseSetting("Files:Endpoint", "http://127.0.0.1:1"));
        var owner = await OwnerWithDraftAsync(api);

        await owner.UploadAsync("identity", PdfWith("Synthetic")).ExpectAsync(HttpStatusCode.ServiceUnavailable, "files_unavailable");

        var document = Assert.Single((await owner.InProgressAsync()).GetProperty("documents").EnumerateArray());
        Assert.Equal("uploading", document.GetProperty("state").GetString());
        var file = document.GetProperty("fileId").GetGuid();
        await owner.RawGetAsync($"verification/files/{file}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await owner.DeleteAsync($"{Draft}/files/{file}").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty((await owner.InProgressAsync()).GetProperty("documents").EnumerateArray());
    }

    private async Task<AdminBrowser> OwnerWithDraftAsync(AdminApi api)
    {
        var administrator = await api.SignedInAsync(await api.EnrolledAsync());
        var (_, _, owner) = await api.BrandWithOwnerAsync(Database, administrator, "owner@example.test");
        await owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        return owner;
    }

    private WebApplication FileWorker(WorkerSettings? settings = null) =>
        BuildWorker(settings, builder => builder.Configuration.AddInMemoryCollection(_server.FileSettings));

    private Task<string> KeyAsync(Guid file) =>
        ScalarAsync($"SELECT object_key FROM seller.evidence_files WHERE id = '{file}'");

    private static IPrivateFileStore Store(AdminApi api) => api.Services.GetRequiredService<IPrivateFileStore>();

    private static async Task<bool> IsStoredAsync(AdminApi api, string key)
    {
        if (!(await Store(api).OpenAsync(key, CancellationToken)).TryGetValue(out var content))
            return false;
        await content.DisposeAsync();
        return true;
    }

    /// <summary>Stores for real, and then does not return until it is released.</summary>
    private sealed class PausedStore : IPrivateFileStore, IDisposable
    {
        private readonly TaskCompletionSource _stored = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _released = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private IPrivateFileStore _real = null!;

        public Task Stored => _stored.Task;

        public PausedStore Over(IPrivateFileStore real)
        {
            _real = real;
            return this;
        }

        public void Release() => _released.TrySetResult();

        public async Task<Result> PutAsync(string key, PrivateFile file, CancellationToken cancellationToken)
        {
            var result = await _real.PutAsync(key, file, cancellationToken);
            _stored.SetResult();
            await _released.Task;
            return result;
        }

        public Task<Result<Stream>> OpenAsync(string key, CancellationToken cancellationToken) => _real.OpenAsync(key, cancellationToken);

        public Task<Result> DeleteAsync(string key, CancellationToken cancellationToken) => _real.DeleteAsync(key, cancellationToken);

        public void Dispose()
        {
            // Lets the API stop when a test fails early.
            Release();
            (_real as IDisposable)?.Dispose();
        }
    }
}
