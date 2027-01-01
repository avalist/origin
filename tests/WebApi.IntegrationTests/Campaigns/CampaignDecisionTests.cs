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

/// <summary>US-065, US-066, US-068 and TF-25-TC04: an operator decides or stops, and the owner takes back or cancels.</summary>
public sealed class CampaignDecisionTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the owner";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private CompleteProduct _complete = null!;
    private Guid _product;
    private Guid _revision;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        (_complete, _revision) = await _owner.PassedProductAsync(_operator, _brand);
        _product = IdOf(_complete);
        await _operator.OpenCampaignsAsync(_brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-065-AC01 and AC02.</summary>
    [Fact]
    public async Task TheOperatorSeesWhatWaitsAndApprovesIt()
    {
        var older = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await _owner.SentCampaignAsync(Launch, _product, _api.Day(2));
        Assert.Equal([older, newer], await PagesAsync("submitted"));

        var page = await _operator.GetAsync(ReviewPath(_brand, older));
        Assert.Equal(("Synthetic Coffee", $"shop-{_brand:N}"), (page.GetProperty("brand").Text("name"), page.GetProperty("brand").Text("slug")));
        var product = Assert.Single(page.GetProperty("products").EnumerateArray());
        Assert.Equal(("ชาตัวอย่าง", _revision, "tea", "fresh", "หอม"), (product.Text("title"),
            product.GetProperty("revisionId").GetGuid(), product.Text("category"), product.Text("taste"), product.Text("notes")));
        Assert.Empty(page.GetProperty("problems").EnumerateArray());
        using (var cover = await _operator.RawGetAsync($"{ReviewPath(_brand, older)}/products/{_product}/cover"))
            Assert.Equal(ImageTests.Png, await cover.Content.ReadAsByteArrayAsync(CancellationToken));
        await _operator.RawGetAsync($"{ReviewPath(_brand, older)}/image").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");

        await _operator.ApproveCampaignAsync(_brand, older);
        await _operator.ApproveCampaignAsync(_brand, newer);

        Assert.Equal([newer, older], await PagesAsync("approved"));
        var read = await _owner.GetAsync($"campaigns/{older}");
        Assert.Equal(("approved", "upcoming", 3), (read.Text("status"), read.Text("phase"), read.GetProperty("version").GetInt32()));
        // The owner never learns who decided.
        Assert.Equal(["decidedAt", "decision", "reason"], Assert.Single(read.GetProperty("decisions").EnumerateArray())
            .EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal([$"{_revision} tea fresh"], await ApprovedFactsAsync(older));
        Assert.Equal([$"operator campaign {older} {_brand} submitted approved"], await QueryAsync($"""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_id, changes->'status'->>'from', changes->'status'->>'to', reason)
            FROM audit.records WHERE action = 'campaign.decided' AND target_id = '{older}'
            """));
        Assert.Equal([$"{_brand}"], await QueryAsync($"""
            SELECT payload->>'brandId' FROM campaigns.outbox_messages
            WHERE type = 'campaigns.campaign_decided.v1' AND aggregate_id = '{older}'
            """));

        async Task<Guid[]> PagesAsync(string filter)
        {
            var first = await _operator.GetAsync($"campaigns?filter={filter}&limit=1");
            var next = await _operator.GetAsync($"campaigns?filter={filter}&limit=1&cursor={first.Text("nextCursor")}");
            Assert.Null(next.Text("nextCursor"));
            return [.. new[] { first, next }.Select(part =>
            {
                var item = Assert.Single(part.GetProperty("items").EnumerateArray());
                Assert.Equal("Synthetic Coffee", item.Text("brandName"));
                return item.GetProperty("id").GetGuid();
            })];
        }
    }

    /// <summary>US-065-AC03. A brand does not share a place with itself.</summary>
    [Fact]
    public async Task CampaignsOfTwoBrandsShareTheSameDays()
    {
        var (otherBrand, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var product = IdOf((await other.PassedProductAsync(_operator, otherBrand)).Product);
        await _operator.OpenCampaignsAsync(otherBrand);
        var mine = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1), 14);
        var theirs = await other.SentCampaignAsync(Featured, product, _api.Day(14));
        await _operator.ApproveCampaignAsync(_brand, await _owner.SentCampaignAsync(Featured, _product, _api.Day(1)));
        Assert.Equal((0, 0), (await SharingAsync(_brand, mine), await SharingAsync(otherBrand, theirs)));

        await _operator.ApproveCampaignAsync(_brand, mine);
        await _operator.ApproveCampaignAsync(otherBrand, theirs);

        Assert.Equal((1, 1), (await SharingAsync(_brand, mine), await SharingAsync(otherBrand, theirs)));

        async Task<int> SharingAsync(Guid brand, Guid campaign) =>
            (await _operator.GetAsync(ReviewPath(brand, campaign))).GetProperty("sharing").GetInt32();
    }

    /// <summary>US-065-AC03 and TF-25-TC04.</summary>
    [Fact]
    public async Task OnlyTheFirstOfTwoDecisionsCounts()
    {
        var colleague = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        for (var round = 0; round < 5; round++)
        {
            var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));

            var answers = await Task.WhenAll(
                _operator.DecideCampaignAsync(_brand, campaign, "approved", products: Seen(_revision)),
                colleague.DecideCampaignAsync(_brand, campaign, "refused", Reason));

            Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(row => row.StatusCode).Order());
            var refused = await answers.Single(row => row.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
            Assert.Equal("campaign_changed", refused.Text("code"));
            Assert.Equal(["1 1 1"], await RecordsAsync(campaign));
            if (answers[0].StatusCode == HttpStatusCode.NoContent)
                await _owner.WithdrawAsync(campaign, "cancel", 3).ExpectAsync(HttpStatusCode.OK);
        }
    }

    /// <summary>US-065-AC04.</summary>
    [Fact]
    public async Task ARequestThatNoLongerHoldsCanOnlyBeReturnedOrRefused()
    {
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        var action = await _operator.EnforceAsync(_brand, "restriction", "product", _product);
        Assert.Equal([$"product_not_shown {_product}"], await ProblemsAsync());
        await _operator.RawGetAsync($"{ReviewPath(_brand, campaign)}/products/{_product}/cover")
            .ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        await RefusedAsync();
        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);

        action = await _operator.EnforceAsync(_brand, "restriction", "brand");
        Assert.Equal(["brand_not_shown"], await ProblemsAsync());
        await RefusedAsync();
        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);

        await StartOnAsync(campaign, 0);
        Assert.Equal(["first_day_passed"], await ProblemsAsync());
        await RefusedAsync();

        Assert.Equal(["0 0 0"], await RecordsAsync(campaign));
        await _operator.DecideCampaignAsync(_brand, campaign, "returned", Reason).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await ProblemsAsync());

        async Task<IEnumerable<string>> ProblemsAsync() => (await _operator.GetAsync(ReviewPath(_brand, campaign)))
            .GetProperty("problems").EnumerateArray().Select(row => $"{row.Text("code")} {row.Text("productId")}".TrimEnd());

        Task RefusedAsync() => _operator.DecideCampaignAsync(_brand, campaign, "approved", products: Seen(_revision))
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_not_showable");
    }

    /// <summary>US-065-AC05.</summary>
    [Fact]
    public async Task AnApprovalCountsOnlyForWhatTheOperatorSaw()
    {
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        await _owner.WithdrawAsync(campaign, "take-back", 2).ExpectAsync(HttpStatusCode.OK);
        await _owner.PutAsync($"campaigns/{campaign}",
            new { version = 3, productIds = (Guid[])[_product], firstDay = _api.Day(2), days = 7 }).ExpectAsync(HttpStatusCode.OK);
        await _owner.SendCampaignAsync(campaign, 4).ExpectAsync(HttpStatusCode.OK);
        await _operator.DecideCampaignAsync(_brand, campaign, "approved", products: Seen(_revision))
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_changed");

        await _owner.PutAsync(_complete.Path, _complete.Edit with { Title = "ชาแก้ไข" }).ExpectAsync(HttpStatusCode.OK);
        var next = await _owner.PublishListingAsync(_complete with { Edit = _complete.Edit with { Version = _complete.Version + 1 } });
        await _operator.DecideCampaignAsync(_brand, campaign, "approved", version: 5, products: Seen(_revision))
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_changed");
        Assert.Equal(["0 0 0"], await RecordsAsync(campaign));

        await _operator.DecideCampaignAsync(_brand, campaign, "approved", version: 5, products: Seen(next))
            .ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([$"{next} tea fresh"], await ApprovedFactsAsync(campaign));
    }

    /// <summary>US-065-AC06 and US-066-AC01.</summary>
    [Fact]
    public async Task AReasonReachesTheOwnerAndStaysAfterTheCorrection()
    {
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        foreach (var reason in (string?[])[null, "too short"])
            await InvalidAsync("returned", reason, null, "reason_invalid");
        await InvalidAsync("approved", Reason, Seen(_revision), "reason_invalid");
        await InvalidAsync("approved", null, null, "decision_invalid");
        await InvalidAsync("taken_back", Reason, null, "decision_invalid");
        var longest = new string('ก', 1000);
        await _operator.DecideCampaignAsync(_brand, campaign, "returned", longest).ExpectAsync(HttpStatusCode.NoContent);

        await _owner.SendCampaignAsync(campaign, 3).ExpectAsync(HttpStatusCode.OK);
        foreach (var page in new[] { await _owner.GetAsync($"campaigns/{campaign}"), await _operator.GetAsync(ReviewPath(_brand, campaign)) })
        {
            Assert.Equal("submitted", page.Text("status"));
            Assert.Equal(longest, Assert.Single(page.GetProperty("decisions").EnumerateArray()).Text("reason"));
        }
        await _operator.DecideCampaignAsync(_brand, campaign, "refused", Reason, version: 4).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["refused", "returned"], (await _owner.GetAsync($"campaigns/{campaign}")).GetProperty("decisions")
            .EnumerateArray().Select(row => row.Text("decision")));
        // The record holds 300 characters, and the decision all of them.
        Assert.Equal([$"returned {longest[..299]}…", $"refused {Reason}"], await QueryAsync("""
            SELECT concat_ws(' ', changes->'status'->>'to', reason) FROM audit.records WHERE action = 'campaign.decided' ORDER BY changes->'status'->>'to' DESC
            """));
        await AssertOverAsync(campaign, 5);

        async Task InvalidAsync(string decision, string? reason, SeenProduct[]? products, string code)
        {
            using var response = await _operator.DecideCampaignAsync(_brand, campaign, decision, reason, products: products);
            Assert.Contains(code, (await response.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);
        }
    }

    /// <summary>US-066-AC02 and AC03.</summary>
    [Fact]
    public async Task AnApprovedCampaignIsTakenBackBeforeItStartsAndCancelledAfter()
    {
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        await _operator.ApproveCampaignAsync(_brand, campaign);

        await _owner.WithdrawAsync(campaign, "take-back", 2).ExpectAsync(HttpStatusCode.Conflict, "campaign_changed");
        await _owner.WithdrawAsync(campaign, "take-back", 3).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal("taken_back", (await _owner.GetAsync($"campaigns/{campaign}")).Text("status"));
        Assert.Equal([""], await ApprovedFactsAsync(campaign));
        await _owner.SendCampaignAsync(campaign, 4).ExpectAsync(HttpStatusCode.OK);
        await _operator.ApproveCampaignAsync(_brand, campaign, 5);

        await StartOnAsync(campaign, 0);
        for (var count = 0; count < 2; count++)
            await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        var next = await _owner.SavedCampaignAsync(Featured, _product, _api.Day(1));
        await _owner.SendCampaignAsync(next).ExpectAsync(HttpStatusCode.Conflict, "campaign_limit");
        await _owner.WithdrawAsync(campaign, "take-back", 6).ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
        var cancelled = await (await _owner.WithdrawAsync(campaign, "cancel", 6)).ExpectAsync(HttpStatusCode.OK);

        Assert.Equal(("cancelled", $"{_api.Day(0):yyyy-MM-dd}"), (cancelled.Text("status"), cancelled.Text("firstDay")));
        Assert.NotNull(cancelled.Text("endedAt"));
        Assert.Equal([$"{_revision} tea fresh"], await ApprovedFactsAsync(campaign));
        await _owner.SendCampaignAsync(next).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal(["taken_back approved taken_back", "cancelled approved cancelled"], await QueryAsync("""
            SELECT concat_ws(' ', split_part(action, '.', 2), changes->'status'->>'from', changes->'status'->>'to')
            FROM audit.records WHERE action IN ('campaign.taken_back', 'campaign.cancelled') AND actor_type = 'brand_user' ORDER BY action DESC
            """));
        await AssertOverAsync(campaign, 7);
    }

    /// <summary>TF-25-TC02: a pause stops approving, but never traps a brand.</summary>
    [Fact]
    public async Task WhileCampaignsAreOffOnlyApprovingStops()
    {
        Guid[] sent =
        [
            await _owner.SentCampaignAsync(Featured, _product, _api.Day(1)),
            await _owner.SentCampaignAsync(Featured, _product, _api.Day(1)),
            await _owner.SentCampaignAsync(Featured, _product, _api.Day(1))
        ];
        await _operator.PauseAsync("campaigns", _brand);

        await _operator.DecideCampaignAsync(_brand, sent[0], "approved", products: Seen(_revision))
            .ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _operator.DecideCampaignAsync(_brand, sent[0], "returned", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideCampaignAsync(_brand, sent[1], "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.WithdrawAsync(sent[2], "take-back", 2).ExpectAsync(HttpStatusCode.OK);
        await _owner.WithdrawAsync(sent[2], "cancel", 3).ExpectAsync(HttpStatusCode.OK);
    }

    /// <summary>US-068-AC06, also while campaigns are off. The home page is in <see cref="PublicCampaignTests"/>.</summary>
    [Fact]
    public async Task AnOperatorStopsAnApprovedCampaignForGood()
    {
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        await _operator.DecideCampaignAsync(_brand, campaign, "stopped", Reason)
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
        await _operator.ApproveCampaignAsync(_brand, campaign);
        await _operator.PauseAsync("campaigns", _brand);
        using (var silent = await _operator.DecideCampaignAsync(_brand, campaign, "stopped", version: 3))
            Assert.Contains("reason_invalid", (await silent.ExpectAsync(HttpStatusCode.BadRequest)).GetRawText(), StringComparison.Ordinal);

        await _operator.DecideCampaignAsync(_brand, campaign, "stopped", Reason, version: 3).ExpectAsync(HttpStatusCode.NoContent);

        var read = await _owner.GetAsync($"campaigns/{campaign}");
        Assert.Equal(("stopped", null), (read.Text("status"), read.Text("phase")));
        Assert.NotNull(read.Text("endedAt"));
        Assert.Empty(read.GetProperty("problems").EnumerateArray());
        var decisions = read.GetProperty("decisions");
        Assert.Equal(("stopped", Reason), (decisions[0].Text("decision"), decisions[0].Text("reason")));
        Assert.Equal([$"{_revision} tea fresh"], await ApprovedFactsAsync(campaign));
        Assert.Equal([$"operator approved stopped {Reason}"], await QueryAsync($"""
            SELECT concat_ws(' ', actor_type, changes->'status'->>'from', changes->'status'->>'to', reason)
            FROM audit.records WHERE action = 'campaign.decided' AND target_id = '{campaign}' AND reason IS NOT NULL
            """));
        Assert.Equal(["2 2 2"], await RecordsAsync(campaign));
        await _operator.ReopenAsync("campaigns", 2, _brand);
        await AssertOverAsync(campaign, 4);
    }

    /// <summary>US-068-AC06: an operator and the owner act on an approved campaign at the same moment.</summary>
    [Fact]
    public async Task OnlyTheFirstOfStoppingAndWithdrawingCounts()
    {
        foreach (var action in (string[])["cancel", "take-back", "cancel", "take-back"])
        {
            var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
            await _operator.ApproveCampaignAsync(_brand, campaign);

            var answers = await Task.WhenAll(
                _operator.DecideCampaignAsync(_brand, campaign, "stopped", Reason, version: 3),
                _owner.WithdrawAsync(campaign, action, 3));

            var refused = await Assert.Single(answers, row => !row.IsSuccessStatusCode).ExpectAsync(HttpStatusCode.Conflict);
            Assert.Equal("campaign_changed", refused.Text("code"));
            var isStopped = answers[0].IsSuccessStatusCode;
            Assert.Equal(isStopped, (await _owner.GetAsync($"campaigns/{campaign}")).Text("status") == "stopped");
            Assert.Equal([isStopped ? "2 2 2" : "1 1 1"], await RecordsAsync(campaign));
        }
    }

    /// <summary>US-068-AC05: who can publish a product learns only whether that stops a campaign.</summary>
    [Fact]
    public async Task WhoeverPublishesAProductLearnsWhetherACampaignStops()
    {
        var editor = await StaffAsync("editor@example.test", BrandRights.ProductsManage);
        var designer = await StaffAsync("designer@example.test", BrandRights.StorefrontManage);
        var (_, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var path = $"products/{_product}/campaign-use";
        var campaign = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        Assert.False(await StopsAsync(_owner, path));

        await _operator.ApproveCampaignAsync(_brand, campaign);

        Assert.True(await StopsAsync(_owner, path));
        Assert.True(await StopsAsync(editor, path));
        Assert.Equal(HttpStatusCode.Forbidden, await designer.StatusAsync(path));
        Assert.False(await StopsAsync(other, path));
        Assert.False(await StopsAsync(_owner, $"products/{Guid.CreateVersion7()}/campaign-use"));
        await StartOnAsync(campaign, -6);
        Assert.True(await StopsAsync(editor, path));
        await StartOnAsync(campaign, -7);
        Assert.False(await StopsAsync(editor, path));

        // Nothing but the answer itself.
        static async Task<bool> StopsAsync(AdminBrowser caller, string path) =>
            Assert.Single((await caller.GetAsync(path)).EnumerateObject(), field => field.Name == "stopsCampaign").Value.GetBoolean();

        async Task<AdminBrowser> StaffAsync(string email, string right)
        {
            var account = await _api.EnrolledAsync(email, Area.Brand);
            await Database.JoinBrandAsync(_brand, email, "staff", right);
            return await _api.SignedInAsync(account);
        }
    }

    /// <summary>Operators never see a draft, and nobody reaches the campaign of another brand.</summary>
    [Fact]
    public async Task OnlyTheRightPeopleReachASentRequest()
    {
        var draft = await _owner.SavedCampaignAsync(Featured, _product, _api.Day(1));
        var sent = await _owner.SentCampaignAsync(Featured, _product, _api.Day(1));
        foreach (var path in (string[])[ReviewPath(_brand, draft), ReviewPath(Guid.CreateVersion7(), sent)])
        {
            foreach (var part in (string[])["", "/image", $"/products/{_product}/cover"])
                await _operator.RawGetAsync(path + part).ExpectAsync(HttpStatusCode.NotFound, "campaign_unknown");
            await _operator.PostAsync(path + "/decide", new { version = 1, decision = "refused", reason = Reason })
                .ExpectAsync(HttpStatusCode.NotFound, "campaign_unknown");
        }

        var (_, _, other) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        foreach (var action in (string[])["take-back", "cancel"])
            await other.WithdrawAsync(sent, action, 2).ExpectAsync(HttpStatusCode.NotFound, "campaign_unknown");

        await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM identity.user_roles");
        foreach (var path in (string[])["campaigns", ReviewPath(_brand, sent), $"{ReviewPath(_brand, sent)}/products/{_product}/cover"])
            await _operator.RawGetAsync(path).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        foreach (var decision in (string[])["refused", "stopped", "approved"])
        {
            await _operator.DecideCampaignAsync(_brand, sent, decision, decision == "approved" ? null : Reason, products: Seen(_revision))
                .ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        }
        Assert.Equal("submitted", (await _owner.GetAsync($"campaigns/{sent}")).Text("status"));
    }

    /// <summary>US-066-AC04.</summary>
    private async Task AssertOverAsync(Guid campaign, int version)
    {
        foreach (var action in (string[])["send", "take-back", "cancel"])
            await _owner.WithdrawAsync(campaign, action, version).ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
        await _owner.PutAsync($"campaigns/{campaign}", new { version }).ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
        await _operator.DecideCampaignAsync(_brand, campaign, "approved", version: version, products: Seen(_revision))
            .ExpectAsync(HttpStatusCode.Conflict, "campaign_state_invalid");
    }

    private SeenProduct[] Seen(Guid revision) => [new(_product, revision)];

    /// <summary>Moves the first day, counted from today, because a request cannot start in the past.</summary>
    private Task StartOnAsync(Guid campaign, int fromToday) => DatabaseFixture.ExecuteAsync(Database.App,
        $"UPDATE campaigns.campaigns SET first_day = '{_api.Day(fromToday):yyyy-MM-dd}' WHERE id = '{campaign}'");

    private Task<IReadOnlyList<string>> ApprovedFactsAsync(Guid campaign) => QueryAsync(
        $"SELECT concat_ws(' ', revision_id, category, taste) FROM campaigns.campaign_products WHERE campaign_id = '{campaign}'");

    /// <summary>How many decisions, audit records and events of decisions exist.</summary>
    private Task<IReadOnlyList<string>> RecordsAsync(Guid campaign) => QueryAsync($"""
        SELECT concat_ws(' ', (SELECT count(*) FROM campaigns.decisions WHERE campaign_id = '{campaign}'),
            (SELECT count(*) FROM audit.records WHERE action = 'campaign.decided' AND target_id = '{campaign}'),
            (SELECT count(*) FROM campaigns.outbox_messages
                WHERE type = 'campaigns.campaign_decided.v1' AND aggregate_id = '{campaign}'))
        """);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
