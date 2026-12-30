using System.Net;
using System.Text.Json;
using System.Text.Json.Nodes;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>Requests to publish, through the API. No worker runs, so every request stays pending.</summary>
public sealed class StorefrontPublicationTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    internal const string Publications = "storefront/publications";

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
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>TF-11-TC06 and TC07, up to the worker.</summary>
    [Fact]
    public async Task ANewerRequestReplacesOneThatIsStillWaiting()
    {
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await SaveAsync(_owner, 0, StorefrontTests.Content("forest", Announcement()));
        var first = await RequestAsync(_owner, 1);
        await SaveAsync(_owner, 1, StorefrontTests.Content("stone", Announcement()));
        var second = await RequestAsync(_owner, 2);

        Assert.Equal([$"{first} 1 1 superseded", $"{second} 2 2 pending"], await QueryAsync("""
            SELECT concat_ws(' ', p.id, v.number, p.generation, p.status) FROM content.publications p
            JOIN content.storefront_versions v ON v.brand_id = p.brand_id AND v.id = p.version_id ORDER BY p.generation
            """));
        Assert.Equal(
            [
                $"content.storefront_publish_requested.v1 {second} 00:00:00",
                $"content.storefront_publish_overdue.v1 {second} 02:00:00"
            ],
            await QueryAsync($"""
                SELECT concat_ws(' ', type, aggregate_id, date_trunc('hour', next_attempt_at - occurred_at + interval '1 minute'))
                FROM content.outbox_messages WHERE aggregate_id = '{second}' ORDER BY next_attempt_at
                """));
        Assert.Equal([$"{first} {_brand}", $"{second} {_brand}"], await QueryAsync(
            "SELECT target_id || ' ' || scope_id FROM audit.records WHERE action = 'storefront.publish_requested' ORDER BY occurred_at"));
        var storefront = await _owner.GetAsync("storefront");
        Assert.Equal("pending", storefront.Text("publicationStatus"));
        Assert.Equal(JsonValueKind.Null, storefront.GetProperty("acknowledgedVersion").ValueKind);
    }

    /// <summary>Two people press the button together.</summary>
    [Fact]
    public async Task OfTwoRequestsAtOnceOnlyOneKeepsWaiting()
    {
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await SaveAsync(_owner, 0, StorefrontTests.Content("forest", Announcement()));

        await Task.WhenAll(RequestAsync(_owner, 1), RequestAsync(_owner, 1));

        Assert.Equal(["superseded", "pending"], await QueryAsync("SELECT status FROM content.publications ORDER BY generation"));
    }

    [Fact]
    public async Task OnlyTheCurrentVersionWithBlocksAndAnOpenActivityCanBeRequested()
    {
        await SaveAsync(_owner, 0, StorefrontTests.Content("forest", Announcement()));
        await RefusedAsync(1, HttpStatusCode.Forbidden, "activity_unavailable");
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await SaveAsync(_owner, 1, StorefrontTests.Content("forest"));

        await RefusedAsync(1, HttpStatusCode.Conflict, "storefront_changed");
        using var empty = await _owner.PostAsync(Publications, new { version = 2 });
        var problem = await empty.ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal("storefront_empty", problem.GetProperty("errors").GetProperty("version")[0].Text("code"));
        Assert.Empty(await QueryAsync("SELECT id::text FROM content.publications"));
    }

    /// <summary>US-022-AC08.</summary>
    [Fact]
    public async Task AnUnfinishedPartMustBeHiddenBeforeARequest()
    {
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        var story = Part("story");
        await SaveAsync(_owner, 0, Templated("story", Announcement(), story));
        await RefusedAsync(1, HttpStatusCode.Conflict, "storefront_incomplete");

        story["hidden"] = true;
        await SaveAsync(_owner, 1, Templated("story", story));
        using (var empty = await _owner.PostAsync(Publications, new { version = 2 }))
            Assert.Contains("storefront_empty", (await empty.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);

        await SaveAsync(_owner, 2, Templated("story", Announcement(), story));
        await RequestAsync(_owner, 3);
    }

    private Task RefusedAsync(int version, HttpStatusCode status, string code) =>
        _owner.PostAsync(Publications, new { version }).ExpectAsync(status, code);

    internal static async Task<Guid> RequestAsync(AdminBrowser browser, int version)
    {
        var publication = await browser.ExpectAsync(HttpStatusCode.Accepted, Publications, new { version });
        Assert.Equal("pending", publication.Text("status"));
        return publication.GetProperty("id").GetGuid();
    }

    internal static JsonObject Announcement() =>
        new() { ["id"] = Guid.CreateVersion7(), ["type"] = "announcement", ["schemaVersion"] = 1, ["text"] = "เปิดวันจันทร์" };

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
