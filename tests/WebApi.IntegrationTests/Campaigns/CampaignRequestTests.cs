using System.Net;
using System.Text.Json;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Campaigns.CampaignRequests;

namespace Origin.WebApi.IntegrationTests.Campaigns;

/// <summary>US-064, TF-25-TC02 and TC03: the owner prepares and sends a request.</summary>
public sealed class CampaignRequestTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private Guid _product;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        _product = IdOf((await _owner.PassedProductAsync(_operator, _brand)).Product);
        await _operator.OpenCampaignsAsync(_brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-064-AC01.</summary>
    [Fact]
    public async Task AnUnfinishedRequestIsCompletedAndSent()
    {
        var saved = await _owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new { type = Featured });
        var path = $"campaigns/{saved.Text("id")}";
        var refused = await _owner.ExpectAsync(HttpStatusCode.Conflict, path + "/send", new { version = 1 });
        Assert.Equal("campaign_incomplete", refused.Text("code"));
        Assert.Equal(["productIds campaign_products_invalid", "firstDay campaign_days_invalid", "days campaign_period_invalid"],
            refused.Fields());

        var content = new { version = 1, productIds = (Guid[])[_product], firstDay = _api.Day(1), days = 14 };
        await _owner.PutAsync(path, content).ExpectAsync(HttpStatusCode.OK);
        await _owner.PutAsync(path, content).ExpectAsync(HttpStatusCode.Conflict, "campaign_changed");
        var sent = await _owner.ExpectAsync(HttpStatusCode.OK, path + "/send", new { version = 2 });

        Assert.Equal(("submitted", 3, _product, "ชาตัวอย่าง"), (sent.Text("status"), sent.GetProperty("version").GetInt32(),
            sent.GetProperty("products")[0].GetProperty("id").GetGuid(), sent.GetProperty("products")[0].Text("title")));
        Assert.Equal($"{_api.Day(14):yyyy-MM-dd}", sent.Text("lastDay"));
        var read = await _owner.GetAsync(path);
        // The database rounds times, so they can differ from the answer to the change.
        foreach (var field in sent.EnumerateObject().Where(field => !field.Name.EndsWith("At", StringComparison.Ordinal)))
            Assert.True(JsonElement.DeepEquals(field.Value, read.GetProperty(field.Name)), field.Name);
        Assert.Equal("submitted", Assert.Single((await _owner.GetAsync("campaigns")).EnumerateArray()).Text("status"));
        await _owner.PutAsync(path, content with { version = 3 }).ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
        await _owner.DeleteAsync(path + "?version=3").ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");

        Assert.Equal([$"campaign.sent brand_user campaign {saved.Text("id")} {_brand} draft submitted"], await QueryAsync("""
            SELECT concat_ws(' ', action, actor_type, target_type, target_id, scope_id, changes->'status'->>'from', changes->'status'->>'to')
            FROM audit.records WHERE action LIKE 'campaign.%'
            """));
        Assert.Equal([$"campaigns.campaign_submitted.v1 {saved.Text("id")} 3"], await QueryAsync(
            "SELECT concat_ws(' ', type, aggregate_id, aggregate_version) FROM campaigns.outbox_messages"));
    }

    /// <summary>US-064-AC02 for products.</summary>
    [Fact]
    public async Task OnlyProductsThatVisitorsCanSeeAreAccepted()
    {
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var foreign = IdOf((await other.PassedProductAsync(_operator, otherBrand)).Product);
        var refused = await _owner.ExpectAsync(HttpStatusCode.Conflict, "campaigns",
            new { type = Launch, productIds = (Guid[])[foreign] });
        Assert.Equal("campaign_not_showable", refused.Text("code"));
        Assert.Equal(["productIds campaign_products_invalid"], refused.Fields());

        var draft = await _owner.SavedCampaignAsync(Launch, _product, _api.Day(1));
        Assert.Equal([_product], await ChoicesAsync());
        await _operator.EnforceAsync(_brand, "restriction", "product", _product);

        Assert.Empty(await ChoicesAsync());
        await _owner.SendCampaignAsync(draft).ExpectAsync(HttpStatusCode.Conflict, "campaign_not_showable");
        await _owner.PutAsync($"campaigns/{draft}", new { version = 1, productIds = (Guid[])[_product] })
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_not_showable");
        // The owner still reads which product it was.
        Assert.Equal("ชาตัวอย่าง", (await _owner.GetAsync($"campaigns/{draft}")).GetProperty("products")[0].Text("title"));

        async Task<IEnumerable<Guid>> ChoicesAsync() => (await _owner.GetAsync("campaigns/options"))
            .GetProperty("products").EnumerateArray().Select(row => row.GetProperty("id").GetGuid());
    }

    /// <summary>US-064-AC04.</summary>
    [Fact]
    public async Task TheFormSaysHowManyCampaignsOfOthersShareEachDay()
    {
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var product = IdOf((await other.PassedProductAsync(_operator, otherBrand)).Product);
        await _operator.OpenCampaignsAsync(otherBrand);
        // Neither a waiting request nor one of the caller counts.
        await _operator.ApproveCampaignAsync(_brand, await _owner.SentCampaignAsync(Featured, _product, _api.Day(1)));
        var launch = await other.SentCampaignAsync(Launch, product, _api.Day(3));
        Assert.Empty((await _owner.GetAsync("campaigns/options")).GetProperty("shared").EnumerateArray());
        await _operator.ApproveCampaignAsync(otherBrand, launch);
        await _operator.ApproveCampaignAsync(otherBrand, await other.SentCampaignAsync(Featured, product, _api.Day(1)));
        await _operator.ApproveCampaignAsync(otherBrand, await other.SentCampaignAsync(Featured, product, _api.Day(7)));

        var options = await _owner.GetAsync("campaigns/options");

        Assert.Equal(
            [
                .. Enumerable.Range(1, 13).Select(day => $"{Featured} fresh {_api.Day(day):yyyy-MM-dd} {(day == 7 ? 2 : 1)}"),
                $"{Launch}  {_api.Day(3):yyyy-MM-dd} 1"
            ],
            options.GetProperty("shared").EnumerateArray()
                .Select(row => $"{row.Text("type")} {row.Text("taste")} {row.Text("day")} {row.GetProperty("count").GetInt32()}"));
        Assert.DoesNotContain(otherBrand.ToString(), options.GetRawText(), StringComparison.Ordinal);
        Assert.Equal((1, 3), (options.GetProperty("openCount").GetInt32(), options.GetProperty("openLimit").GetInt32()));
        Assert.Equal(($"{_api.Day(1):yyyy-MM-dd}", $"{_api.Day(60):yyyy-MM-dd}"), (options.Text("firstDay"), options.Text("lastDay")));
    }

    /// <summary>US-064-AC05 and TF-25-TC03.</summary>
    [Fact]
    public async Task RequestsSentAtTheSameMomentNeverPassTheLimit()
    {
        for (var round = 0; round < 5; round++)
        {
            var drafts = new List<Guid>();
            for (var count = 0; count < 6; count++)
                drafts.Add(await _owner.SavedCampaignAsync(Featured, _product, _api.Day(1)));

            var answers = await Task.WhenAll(drafts.Select(draft => _owner.SendCampaignAsync(draft)));

            Assert.Equal(3, answers.Count(answer => answer.StatusCode == HttpStatusCode.OK));
            foreach (var answer in answers.Where(answer => answer.StatusCode != HttpStatusCode.OK))
                Assert.Equal("campaign_limit", (await answer.ExpectAsync(HttpStatusCode.Conflict)).Text("code"));
            Assert.Equal(["3"], await QueryAsync("SELECT count(*)::text FROM campaigns.campaigns WHERE status = 'submitted'"));
            await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM campaigns.campaigns");
        }

        // A campaign counts until its last day ends.
        Guid[] sent = [await SentAsync(), await SentAsync(), await SentAsync()];
        await _operator.ApproveCampaignAsync(_brand, sent[0]);
        await DatabaseFixture.ExecuteAsync(Database.App, $"""
            UPDATE campaigns.campaigns SET first_day = '{_api.Day(-6):yyyy-MM-dd}' WHERE id = '{sent[0]}'
            """);
        var next = await _owner.SavedCampaignAsync(Featured, _product, _api.Day(1));
        await _owner.SendCampaignAsync(next).ExpectAsync(HttpStatusCode.Conflict, "campaign_limit");
        Assert.Equal("running", (await _owner.GetAsync($"campaigns/{sent[0]}")).Text("phase"));
        await DatabaseFixture.ExecuteAsync(Database.App, $"""
            UPDATE campaigns.campaigns SET first_day = '{_api.Day(-7):yyyy-MM-dd}' WHERE id = '{sent[0]}'
            """);
        await _owner.SendCampaignAsync(next).ExpectAsync(HttpStatusCode.OK);

        Task<Guid> SentAsync() => _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
    }

    [Fact]
    public async Task ABrandHasAtMostTenRequestsThatWereNeverSent()
    {
        for (var count = 0; count < 9; count++)
            await _owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new { type = Launch });

        var both = await Task.WhenAll(
            _owner.PostAsync("campaigns", new { type = Launch }), _owner.PostAsync("campaigns", new { type = Launch }));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], both.Select(row => row.StatusCode).Order());
        await _owner.RefusedAsync(HttpStatusCode.Conflict, "campaign_draft_limit", "campaigns", new { type = Launch });
        var draft = (await _owner.GetAsync("campaigns"))[0].Text("id");
        await _owner.DeleteAsync($"campaigns/{draft}?version=1").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new { type = Launch });
    }

    /// <summary>US-064-AC06.</summary>
    [Fact]
    public async Task OnlyTheOwnerOfTheBrandGetsThrough()
    {
        var draft = await _owner.SavedCampaignAsync(Launch, _product, _api.Day(1));
        const string email = "staff@example.test";
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", [.. BrandRights.All]);
        var staff = await _api.SignedInAsync(account);
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await _operator.OpenCampaignsAsync(otherBrand);

        foreach (var (caller, status, code) in ((AdminBrowser, HttpStatusCode, string?)[])
                 [(staff, HttpStatusCode.Forbidden, null), (other, HttpStatusCode.NotFound, "campaign_unknown")])
        {
            await caller.RawGetAsync($"campaigns/{draft}").ExpectAsync(status, code);
            await caller.PutAsync($"campaigns/{draft}", new { version = 1 }).ExpectAsync(status, code);
            await caller.SendCampaignAsync(draft).ExpectAsync(status, code);
            await caller.DeleteAsync($"campaigns/{draft}?version=1").ExpectAsync(status, code);
        }
        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync("campaigns/options"));
        Assert.Empty((await other.GetAsync("campaigns")).EnumerateArray());
        Assert.Equal("draft", (await _owner.GetAsync($"campaigns/{draft}")).Text("status"));
    }

    /// <summary>TF-25-TC02.</summary>
    [Fact]
    public async Task WhileCampaignsAreOffOnlySavingAndSendingStop()
    {
        var (_, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await other.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "campaigns", new { type = Launch });
        Assert.False((await other.GetAsync("campaigns/options")).GetProperty("isOpen").GetBoolean());

        var draft = await _owner.SavedCampaignAsync(Launch, _product, _api.Day(1));
        Assert.True((await _owner.GetAsync("campaigns/options")).GetProperty("isOpen").GetBoolean());
        await _operator.PauseAsync("campaigns", _brand);

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "campaigns", new { type = Launch });
        await _owner.PutAsync($"campaigns/{draft}", new { version = 1 }).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _owner.SendCampaignAsync(draft).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        Assert.Equal("draft", (await _owner.GetAsync($"campaigns/{draft}")).Text("status"));
        await _owner.DeleteAsync($"campaigns/{draft}?version=1").ExpectAsync(HttpStatusCode.NoContent);

        // An approval for everything opens campaigns for a brand that nobody paused.
        await _operator.ApproveAsync("campaigns");
        await other.ExpectAsync(HttpStatusCode.Created, "campaigns", new { type = Launch });
        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "campaigns", new { type = Launch });
    }

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
