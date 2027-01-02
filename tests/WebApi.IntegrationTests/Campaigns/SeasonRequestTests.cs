using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Campaigns.CampaignRequests;

namespace Origin.WebApi.IntegrationTests.Campaigns;

/// <summary>US-069 and US-070: brands join a season with a product each, and visitors see it on its days.</summary>
public sealed class SeasonRequestTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Name = "เทศกาลตัวอย่าง";
    private const string Text = "ข้อความตัวอย่างสำหรับเทศกาลนี้";
    private const string Reason = "Synthetic reason for the owner";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Seller _mine = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        _mine = await SellerAsync();
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-069-AC01 and AC04, and US-070-AC01.</summary>
    [Fact]
    public async Task AProductJoinsASeasonAndIsShownOnItsDays()
    {
        var season = await CreatedAsync(limit: 2);
        Assert.Empty(await OptionsAsync(_mine));
        // One that was never opened looks unknown.
        foreach (var id in (Guid?[])[season, Guid.NewGuid(), null])
        {
            var refused = await _mine.Owner.ExpectAsync(
                HttpStatusCode.BadRequest, "campaigns", new { type = Seasonal, seasonId = id });
            Assert.Equal(["seasonId campaign_season_invalid"], refused.Fields());
        }
        await SwitchAsync(season, "open", 1);
        var option = Assert.Single(await OptionsAsync(_mine));
        Assert.Equal((Name, $"{_api.Day(3):O}", 2, 0, true, null), (option.Text("name"), option.Text("firstDay"),
            option.GetProperty("productLimit").GetInt32(), option.GetProperty("approvedCount").GetInt32(),
            option.GetProperty("takesRequests").GetBoolean(), option.Text("campaignId")));

        var campaign = await SentAsync(_mine, season);
        Assert.Equal($"{campaign}", Assert.Single(await OptionsAsync(_mine)).Text("campaignId"));
        var listed = Assert.Single((await _mine.Owner.GetAsync("campaigns")).EnumerateArray());
        Assert.Equal((Name, $"{_api.Day(3):O}", $"{_api.Day(12):O}"),
            (listed.Text("seasonName"), listed.Text("firstDay"), listed.Text("lastDay")));
        // Another request does not belong to the season.
        await _mine.Owner.SentCampaignAsync(Launch, _mine.Product, _api.Day(1));
        var sent = Assert.Single((await _operator.GetAsync($"campaigns?seasonId={season}")).GetProperty("items").EnumerateArray());
        Assert.Equal((Name, $"{campaign}"), (sent.Text("seasonName"), sent.Text("id")));
        var page = await _operator.GetAsync(ReviewPath(_mine.Brand, campaign));
        Assert.Equal((JsonValueKind.Null, 1), (page.GetProperty("sharing").ValueKind,
            page.GetProperty("season").GetProperty("waitingCount").GetInt32()));

        using (var unseen = await _operator.DecideCampaignAsync(_mine.Brand, campaign, "approved", products: Seen(page)))
            Assert.Equal(["seasonVersion decision_invalid"], (await unseen.ExpectAsync(HttpStatusCode.BadRequest)).Fields());
        await _operator.ApproveCampaignAsync(_mine.Brand, campaign);

        var fixedDays = await _operator.GetAsync($"seasons/{season}");
        Assert.Equal((true, 0, 1, 2), (fixedDays.GetProperty("areDaysFixed").GetBoolean(),
            fixedDays.GetProperty("waitingCount").GetInt32(), fixedDays.GetProperty("approvedCount").GetInt32(),
            fixedDays.GetProperty("version").GetInt32()));
        await _operator.PutAsync($"seasons/{season}", Body(4, 12, 2, version: 2))
            .ExpectAsync(HttpStatusCode.Conflict, "season_days_fixed");
        await _operator.PutAsync($"seasons/{season}", Body(3, 12, 1, version: 2)).ExpectAsync(HttpStatusCode.OK);

        Assert.Equal(JsonValueKind.Null, (await PublicAsync()).ValueKind);
        await MoveAsync(season, 0, 9);
        var shown = await PublicAsync();
        // Exactly these fields, so that no ID or number of a season gets out.
        Assert.Equal(["lastDay", "name", "products", "text"],
            shown.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Equal((Name, Text, $"{_api.Day(9):O}"), (shown.Text("name"), shown.Text("text"), shown.Text("lastDay")));
        Assert.Equal([_mine.Product], ProductsOf(shown));
        await MoveAsync(season, -10, -1);
        Assert.Equal(JsonValueKind.Null, (await PublicAsync()).ValueKind);
    }

    /// <summary>US-070-AC02 and AC07.</summary>
    [Fact]
    public async Task ABrandHasOneRequestForEachSeasonThatCountsLikeOthers()
    {
        var season = await OpenedAsync(limit: 2);
        for (var round = 0; round < 5; round++)
        {
            var body = new { type = Seasonal, seasonId = season };
            var both = await Task.WhenAll(_mine.Owner.PostAsync("campaigns", body), _mine.Owner.PostAsync("campaigns", body));
            Assert.Single(both, row => row.StatusCode == HttpStatusCode.Created);
            Assert.Equal("campaign_season_taken", (await both.Single(row => row.StatusCode != HttpStatusCode.Created)
                .ExpectAsync(HttpStatusCode.Conflict)).Text("code"));
            await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM campaigns.campaigns");
        }

        var first = await SentAsync(_mine, season);
        await _operator.DecideCampaignAsync(_mine.Brand, first, "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);
        var second = await SentAsync(_mine, season);
        await _mine.Owner.WithdrawAsync(second, "cancel", 2).ExpectAsync(HttpStatusCode.OK);
        var third = await SentAsync(_mine, season);
        await _operator.ApproveCampaignAsync(_mine.Brand, third);
        await _operator.DecideCampaignAsync(_mine.Brand, third, "stopped", Reason, 3).ExpectAsync(HttpStatusCode.NoContent);

        await SentAsync(_mine, season);
        for (var count = 0; count < 2; count++)
            await _mine.Owner.SentCampaignAsync(Launch, _mine.Product, _api.Day(1));
        var more = await _mine.Owner.SavedCampaignAsync(Launch, _mine.Product, _api.Day(1));
        await _mine.Owner.SendCampaignAsync(more).ExpectAsync(HttpStatusCode.Conflict, "campaign_limit");
    }

    /// <summary>US-069-AC05 and US-070-AC03.</summary>
    [Fact]
    public async Task ClosingEndsOnlyNewRequests()
    {
        var other = await SellerAsync("other@example.test");
        var season = await OpenedAsync(limit: 2);
        var returned = await SentAsync(_mine, season);
        await _operator.DecideCampaignAsync(_mine.Brand, returned, "returned", Reason).ExpectAsync(HttpStatusCode.NoContent);
        var draft = await SavedAsync(other, season);
        await SwitchAsync(season, "close", 2);

        Assert.Empty(await OptionsAsync(other));
        await other.Owner.SendCampaignAsync(draft).ExpectAsync(HttpStatusCode.Conflict, "season_closed");
        await other.Owner.DeleteAsync($"campaigns/{draft}?version=1").ExpectAsync(HttpStatusCode.NoContent);
        await other.Owner.RefusedAsync(
            HttpStatusCode.Conflict, "season_closed", "campaigns", new { type = Seasonal, seasonId = season });

        await _mine.Owner.SendCampaignAsync(returned, 3).ExpectAsync(HttpStatusCode.OK);
        await _operator.ApproveCampaignAsync(_mine.Brand, returned, 4);
        await MoveAsync(season, 0, 9);
        Assert.Equal([_mine.Product], ProductsOf(await PublicAsync()));
    }

    /// <summary>US-069-AC06. An approval counts only for the season that the operator saw.</summary>
    [Fact]
    public async Task AWaitingRequestFollowsASeasonThatMoves()
    {
        var season = await OpenedAsync(limit: 2);
        var campaign = await SentAsync(_mine, season);
        var approve = await _operator.ApprovingAsync(_mine.Brand, campaign);
        await _operator.PutAsync($"seasons/{season}", Body(5, 20, 2, version: 2)).ExpectAsync(HttpStatusCode.OK);

        foreach (var read in new[]
                 { await _mine.Owner.GetAsync($"campaigns/{campaign}"), await _operator.GetAsync(ReviewPath(_mine.Brand, campaign)) })
        {
            Assert.Equal(("submitted", $"{_api.Day(5):O}", 16, $"{_api.Day(20):O}"),
                (read.Text("status"), read.Text("firstDay"), read.GetProperty("days").GetInt32(), read.Text("lastDay")));
        }
        await approve().ExpectAsync(HttpStatusCode.Conflict, "campaign_changed");
        await _operator.ApproveCampaignAsync(_mine.Brand, campaign);

        // Taking it back does not free the days.
        await _mine.Owner.WithdrawAsync(campaign, "take-back", 3).ExpectAsync(HttpStatusCode.OK);
        await _operator.PutAsync($"seasons/{season}", Body(6, 20, 2, version: 3))
            .ExpectAsync(HttpStatusCode.Conflict, "season_days_fixed");
    }

    /// <summary>US-070-AC05.</summary>
    [Fact]
    public async Task ASeasonNeverHasMoreProductsThanItAllows()
    {
        var other = await SellerAsync("other@example.test");
        var colleague = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        var season = await OpenedAsync(limit: 1);
        for (var round = 0; round < 5; round++)
        {
            var (mine, theirs) = (await SentAsync(_mine, season), await SentAsync(other, season));
            var approveMine = await _operator.ApprovingAsync(_mine.Brand, mine);
            var approveTheirs = await colleague.ApprovingAsync(other.Brand, theirs);

            var answers = await Task.WhenAll(approveMine(), approveTheirs());

            Assert.Single(answers, row => row.StatusCode == HttpStatusCode.NoContent);
            Assert.Equal("season_full", (await answers.Single(row => row.StatusCode != HttpStatusCode.NoContent)
                .ExpectAsync(HttpStatusCode.Conflict)).Text("code"));
            var (approved, waiting) = answers[0].StatusCode == HttpStatusCode.NoContent
                ? ((_mine, mine), (other, theirs)) : ((other, theirs), (_mine, mine));
            var page = await waiting.Item1.Owner.GetAsync($"campaigns/{waiting.Item2}");
            Assert.Equal(("submitted", "season_full"),
                (page.Text("status"), Assert.Single(page.GetProperty("problems").EnumerateArray()).Text("code")));

            await _operator.DecideCampaignAsync(approved.Item1.Brand, approved.Item2, "stopped", Reason, 3)
                .ExpectAsync(HttpStatusCode.NoContent);
            await _operator.ApproveCampaignAsync(waiting.Item1.Brand, waiting.Item2);
            await DatabaseFixture.ExecuteAsync(Database.Migrator, "TRUNCATE campaigns.campaigns CASCADE");
        }
    }

    [Fact]
    public async Task TheNumberCannotGoBelowThoseApproved()
    {
        var other = await SellerAsync("other@example.test");
        var season = await OpenedAsync(limit: 2);
        foreach (var seller in (Seller[])[_mine, other])
            await _operator.ApproveCampaignAsync(seller.Brand, await SentAsync(seller, season));

        await _operator.PutAsync($"seasons/{season}", Body(3, 12, 1, version: 2))
            .ExpectAsync(HttpStatusCode.Conflict, "season_limit_too_low");
    }

    /// <summary>US-070-AC04 and AC06.</summary>
    [Fact]
    public async Task DuringTheSeasonProductsComeAndGoOneByOne()
    {
        var other = await SellerAsync("other@example.test");
        var season = await OpenedAsync(limit: 2);
        var (mine, theirs) = (await SentAsync(_mine, season), await SentAsync(other, season));
        await _operator.ApproveCampaignAsync(_mine.Brand, mine);
        await MoveAsync(season, -9, 0);
        Assert.Equal([_mine.Product], ProductsOf(await PublicAsync()));

        await MoveAsync(season, -10, -1);
        var page = await _operator.GetAsync(ReviewPath(other.Brand, theirs));
        Assert.Equal(["season_over"], page.GetProperty("problems").EnumerateArray().Select(row => row.Text("code")));
        await (await _operator.ApprovingAsync(other.Brand, theirs))().ExpectAsync(HttpStatusCode.Conflict, "campaign_not_showable");
        await MoveAsync(season, -9, 0);
        await _operator.ApproveCampaignAsync(other.Brand, theirs);
        Assert.Equal(new[] { _mine.Product, other.Product }.Order(), ProductsOf(await PublicAsync()).Order());

        var hidden = await _operator.EnforceAsync(_mine.Brand, "restriction", "product", _mine.Product);
        Assert.Equal([other.Product], ProductsOf(await PublicAsync()));
        await _operator.LiftAsync(_mine.Brand, hidden).ExpectAsync(HttpStatusCode.NoContent);

        var edit = _mine.Complete.Edit with { Title = "ชาแก้ไข" };
        await _mine.Owner.PutAsync(_mine.Complete.Path, edit).ExpectAsync(HttpStatusCode.OK);
        await _mine.Owner.PublishListingAsync(_mine.Complete with { Edit = edit with { Version = _mine.Complete.Version + 1 } });
        Assert.Equal([other.Product], ProductsOf(await PublicAsync()));
        // The season is full, but approving again needs no new place.
        await _operator.ApproveCampaignAsync(_mine.Brand, mine, 3);
        Assert.Equal(2, ProductsOf(await PublicAsync()).Count());

        await _operator.DecideCampaignAsync(other.Brand, theirs, "stopped", Reason, 3).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([_mine.Product], ProductsOf(await PublicAsync()));
        await _mine.Owner.WithdrawAsync(mine, "cancel", 4).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal(JsonValueKind.Null, (await PublicAsync()).ValueKind);
    }

    /// <summary>A brand with campaigns and one product that visitors can see.</summary>
    private async Task<Seller> SellerAsync(string? email = null)
    {
        var (brand, _, owner) = email is null
            ? await _api.ApprovedSellerAsync(Database, _operator) : await _api.ApprovedSellerAsync(Database, _operator, email);
        var complete = (await owner.PassedProductAsync(_operator, brand)).Product;
        await _operator.OpenCampaignsAsync(brand);
        return new Seller(brand, owner, complete);
    }

    private Dictionary<string, object> Body(int firstDay, int lastDay, int limit, int? version = null)
    {
        var body = new Dictionary<string, object>
        {
            ["name"] = Name, ["text"] = Text, ["firstDay"] = _api.Day(firstDay), ["lastDay"] = _api.Day(lastDay),
            ["lastRequestDay"] = _api.Day(1), ["productLimit"] = limit
        };
        if (version is { } seen)
            body["version"] = seen;
        return body;
    }

    /// <summary>A season of ten days that starts in three days. Its version is 1.</summary>
    private async Task<Guid> CreatedAsync(int limit) =>
        (await _operator.ExpectAsync(HttpStatusCode.Created, "seasons", Body(3, 12, limit))).GetProperty("id").GetGuid();

    /// <summary>The same season, open for requests. Its version is 2.</summary>
    private async Task<Guid> OpenedAsync(int limit)
    {
        var season = await CreatedAsync(limit);
        await SwitchAsync(season, "open", 1);
        return season;
    }

    private Task<JsonElement> SwitchAsync(Guid season, string action, int version) =>
        _operator.ExpectAsync(HttpStatusCode.OK, $"seasons/{season}/{action}", new { version });

    private static async Task<Guid> SavedAsync(Seller seller, Guid season) =>
        (await seller.Owner.ExpectAsync(HttpStatusCode.Created, "campaigns",
            new { type = Seasonal, seasonId = season, productIds = (Guid[])[seller.Product] })).GetProperty("id").GetGuid();

    /// <summary>Its version is 2.</summary>
    private static async Task<Guid> SentAsync(Seller seller, Guid season)
    {
        var campaign = await SavedAsync(seller, season);
        await seller.Owner.SendCampaignAsync(campaign).ExpectAsync(HttpStatusCode.OK);
        return campaign;
    }

    /// <summary>Moves the season and what is approved for it. Waiting for the day would end the sessions of this test.</summary>
    private Task MoveAsync(Guid season, int firstDay, int lastDay) => DatabaseFixture.ExecuteAsync(Database.App, $"""
        UPDATE campaigns.seasons SET first_day = '{_api.Day(firstDay):yyyy-MM-dd}', last_day = '{_api.Day(lastDay):yyyy-MM-dd}'
            WHERE id = '{season}';
        UPDATE campaigns.campaigns SET first_day = '{_api.Day(firstDay):yyyy-MM-dd}'
            WHERE season_id = '{season}' AND first_day IS NOT NULL
        """);

    private static async Task<IEnumerable<JsonElement>> OptionsAsync(Seller seller) =>
        (await seller.Owner.GetAsync("campaigns/options")).GetProperty("seasons").EnumerateArray();

    private async Task<JsonElement> PublicAsync()
    {
        using var response = await _api.PublicGetAsync("campaigns");
        return (await response.ExpectAsync(HttpStatusCode.OK)).GetProperty("season");
    }

    private static IEnumerable<Guid> ProductsOf(JsonElement season) =>
        season.GetProperty("products").EnumerateArray().Select(product => product.GetProperty("id").GetGuid());

    private static SeenProduct[] Seen(JsonElement page) => [.. page.GetProperty("products").EnumerateArray()
        .Select(row => new SeenProduct(row.GetProperty("id").GetGuid(), row.GetProperty("revisionId").GetGuid()))];

    private sealed record Seller(Guid Brand, AdminBrowser Owner, CompleteProduct Complete)
    {
        public Guid Product => IdOf(Complete);
    }
}
