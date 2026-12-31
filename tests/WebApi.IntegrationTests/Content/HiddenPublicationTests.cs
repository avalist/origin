using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Outbox;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Content.StorefrontPublicationTests;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;

namespace Origin.WebApi.IntegrationTests.Content;

/// <summary>TF-12-TC02: a request to publish that still waits when an operator hides something, through the worker.</summary>
public sealed class HiddenPublicationTests(DatabaseFixture server) : OutboxTest(server)
{
    private readonly DatabaseFixture _server = server;

    [Theory]
    [InlineData("brand", "failed storefront_scope_denied")]
    [InlineData("storefront", "acknowledged")]
    public async Task OnlyAHiddenBrandStopsAWaitingRequest(string target, string expected)
    {
        await using var api = Database.ApiWithFiles(_server);
        var administrator = await api.SignedInAsync(await api.EnrolledAsync());
        var (brand, _, owner) = await api.ApprovedSellerAsync(Database, administrator);
        await administrator.ApproveAsync("public_publishing", brandId: brand);
        await SaveAsync(owner, 0, StorefrontTests.Content("forest", Announcement()));
        var publication = await RequestAsync(owner, 1);
        await administrator.EnforceAsync(brand, "restriction", target);

        await using (var worker = BuildWorker())
        {
            await worker.StartAsync(CancellationToken);
            await UntilAsync($"SELECT 'done' FROM content.publications WHERE id = '{publication}' AND status <> 'pending'");
            await worker.StopAsync(CancellationToken);
        }

        Assert.Equal(expected, await ScalarAsync("SELECT concat_ws(' ', status, failure_code) FROM content.publications"));
        if (target == "storefront")
            Assert.True((await owner.GetAsync("storefront/draft")).GetProperty("isRestricted").GetBoolean());
    }
}
