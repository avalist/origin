using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Catalogue.Listings;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>
/// US-052 and US-053: from a version in review to its decision, correction and next version. Some tests change taxonomy terms,
/// which are not reset between tests, so each test has a fresh database.
/// </summary>
public sealed class ListingReviewTests(DatabaseFixture server) : IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the brand";

    private TestDatabase _database = null!;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Operator _ownerAccount = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private CompleteProduct _product = null!;
    private string _review = null!;

    public async ValueTask InitializeAsync()
    {
        _database = await server.CreateMigratedAsync();
        _api = _database.ApiWithFiles(server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _ownerAccount, _owner) = await _api.ApprovedSellerAsync(_database, _operator);
        _product = await _owner.CompleteProductAsync();
        _review = ReviewPath(_brand, _product);
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>US-052-AC01, and US-051-AC06 for a second product.</summary>
    [Fact]
    public async Task AFirstProductIsHiddenUntilAnOperatorPassesTheVersionTheyRead()
    {
        var id = await _owner.PublishListingAsync(_product);
        var waiting = await _owner.CompleteProductAsync();
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var second = await _owner.PublishListingAsync(waiting);
        Assert.Equal([id, second], await ListedAsync("review"));
        var shown = await _operator.GetAsync($"{_review}/revisions/{id}");
        Assert.True(JsonElement.DeepEquals(await _owner.GetAsync($"{_product.Path}/revisions/{id}"), shown.GetProperty("content")));
        var rights = Assert.Single(shown.GetProperty("imageRights").EnumerateArray());
        Assert.Equal(_product.ImageId, rights.GetProperty("imageId").GetGuid());
        Assert.Equal([_ownerAccount.Email], await QueryAsync(
            $"SELECT email FROM identity.users WHERE id = '{rights.Text("confirmedBy")}'"));

        await _operator.DecideListingAsync(_review, id, "passed", version: 2).ExpectAsync(HttpStatusCode.Conflict, "listing_changed");
        await _operator.DecideListingAsync(_review, id, "passed").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["1 published first_product"], await StatesAsync());
        Assert.Equal([id], await ListedAsync("published"));
        Assert.Equal([$"operator listing {id} {_brand} review published"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_id, changes->'status'->>'from', changes->'status'->>'to')
            FROM audit.records WHERE action = 'listing.decided'
            """));
        // Trust covers what is published from now on, not what is in review already.
        Assert.Equal([second], await ListedAsync("review"));
    }

    /// <summary>US-052-AC02 and US-053-AC01 to AC03.</summary>
    [Fact]
    public async Task AProductStaysInReviewUntilAVersionPassesWhateverTheBrandDoes()
    {
        var first = await _owner.PublishListingAsync(_product);
        await _operator.DecideListingAsync(_review, first, "passed").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.ReviewListingAsync(_review, first, 2, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideListingAsync(_review, first, "refused", Reason, version: 3).ExpectAsync(HttpStatusCode.NoContent);
        var review = (await _owner.GetAsync(_product.Path)).GetProperty("review");
        Assert.Equal(("refused", "operator", Reason, Reason), (review.Text("status"), review.Text("reviewCause"),
            review.Text("reviewReason"), review.Text("decisionReason")));

        await EditAsync("ชาแก้ไข", 0);
        await PublishAsync(1);
        Assert.Equal(["2 review open_review", "1 replaced operator"], await StatesAsync());
        await _owner.PostAsync(_product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        var third = await PublishAsync(1);
        Assert.Equal(["3 review open_review", "2 unpublished open_review", "1 replaced operator"], await StatesAsync());

        await _operator.DecideListingAsync(_review, third, "passed").ExpectAsync(HttpStatusCode.NoContent);
        await EditAsync("ชาแก้ไขอีกครั้ง", 1);
        await PublishAsync(2);
        Assert.Equal("4 published", (await StatesAsync()).First());
        var history = (await _owner.GetAsync(_product.Path + "/revisions"))[3];
        Assert.Equal((Reason, Reason), (history.Text("reviewReason"), history.Text("decisionReason")));
        Assert.Equal("ชาตัวอย่าง", (await _owner.GetAsync($"{_product.Path}/revisions/{first}")).Text("title"));
        Assert.Empty(await QueryAsync($"SELECT 'found' FROM audit.records r WHERE r::text LIKE '%{Reason}%'"));
        // Versions 1, 2 and 3 were news for operators. The owner hears of two decisions on 1 and its review, and of one on 3.
        // Versions 1, 3 and 4 were published.
        Assert.Equal(["catalogue.listing_decided.v1 4", "catalogue.listing_published.v1 3", "catalogue.listing_submitted.v1 3"], await QueryAsync("""
            SELECT concat_ws(' ', type, count(*)) FROM catalogue.outbox_messages
            WHERE type LIKE 'catalogue.listing%' GROUP BY type ORDER BY 1
            """));
    }

    /// <summary>US-052-AC03. A pause does not keep a product up.</summary>
    [Fact]
    public async Task APublishedVersionCanBePutIntoReviewDuringAPause()
    {
        var first = await _owner.PublishListingAsync(_product);
        await _operator.ReviewListingAsync(_review, first, 1, Reason).ExpectAsync(HttpStatusCode.Conflict, "listing_not_published");
        await _operator.DecideListingAsync(_review, first, "passed").ExpectAsync(HttpStatusCode.NoContent);
        await EditAsync("ชาแก้ไข", 0);
        var second = await PublishAsync(1);
        await _operator.PauseAsync("brand_onboarding", _brand);

        await _operator.ReviewListingAsync(_review, first, 3, Reason).ExpectAsync(HttpStatusCode.Conflict, "listing_changed");
        await _operator.ReviewListingAsync(_review, second, 1, Reason).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["2 review operator", "1 replaced first_product"], await StatesAsync());
        await _operator.DecideListingAsync(_review, second, "passed", version: 2)
            .ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        Assert.Equal([$"operator {second} {_brand}"], await QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_id, scope_id) FROM audit.records WHERE action = 'listing.review_started'"));
    }

    /// <summary>US-052-AC04.</summary>
    [Fact]
    public async Task OnlyTheFirstOfTwoActionsCounts()
    {
        var colleague = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        var first = await _owner.PublishListingAsync(_product);

        Assert.Equal("listing_changed", await RefusedOfAsync(
            _operator.DecideListingAsync(_review, first, "refused", Reason),
            colleague.DecideListingAsync(_review, first, "passed")));

        // The brand can unpublish a refused version too, so only the decision can lose.
        await EditAsync("ชาแก้ไข", 0);
        var second = await PublishAsync(1);
        var answers = await Task.WhenAll(
            _operator.DecideListingAsync(_review, second, "refused", Reason),
            _owner.PostAsync(_product.Path + "/unpublish"));
        Assert.Equal(HttpStatusCode.NoContent, answers[1].StatusCode);
        Assert.Contains(answers[0].StatusCode, new[] { HttpStatusCode.NoContent, HttpStatusCode.Conflict });
        Assert.StartsWith("2 unpublished", (await StatesAsync()).First(), StringComparison.Ordinal);
        await _operator.DecideListingAsync(_review, second, "refused", Reason).ExpectAsync(HttpStatusCode.Conflict, "listing_changed");
    }

    /// <summary>US-052-AC05.</summary>
    [Fact]
    public async Task ARetiredTermOrAnEndedBrandApprovalStopsPassingButNotRefusing()
    {
        var id = await _owner.PublishListingAsync(_product);
        await _operator.PutAsync($"taxonomy/{_product.Edit.Tags[0]}", new { version = 1, label = "เลิกใช้", retired = true })
            .ExpectAsync(HttpStatusCode.OK);
        await _operator.DecideListingAsync(_review, id, "passed").ExpectAsync(HttpStatusCode.Conflict, "listing_term_retired");
        var row = Assert.Single((await _operator.GetAsync(_review)).GetProperty("revisions").EnumerateArray());
        Assert.Equal(_product.Edit.Tags[0], Assert.Single(row.GetProperty("retiredTerms").EnumerateArray()).GetProperty("id").GetGuid());

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });
        await _operator.DecideListingAsync(_review, id, "passed").ExpectAsync(HttpStatusCode.Conflict, "listing_brand_not_eligible");
        Assert.False((await _operator.GetAsync(_review)).GetProperty("brandIsEligible").GetBoolean());
        Assert.Equal(["1 review first_product"], await StatesAsync());

        await _operator.DecideListingAsync(_review, id, "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>US-052-AC06.</summary>
    [Fact]
    public async Task OnlyOperatorsReviewAndOnlyWhatThisBrandPublished()
    {
        await _operator.RawGetAsync(_review).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        var id = await _owner.PublishListingAsync(_product);
        var revision = $"{_review}/revisions/{id}";
        foreach (var path in (string[])["listings", _review, revision, $"{revision}/images/{_product.ImageId}"])
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                await _api.StatusWithTokenAsync(_owner.Token!, path, Area.Admin, Area.Admin));
        }
        var withBrandToken = _api.Browser();
        withBrandToken.Receive($"{AdminApi.SessionCookieOf(Area.Admin)}={_owner.Token}; Path=/; Secure; HttpOnly");
        foreach (var action in (string[])["decide", "review"])
        {
            await _api.Browser().RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", $"{revision}/{action}", new { });
            await withBrandToken.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", $"{revision}/{action}", new { });
        }
        Assert.Equal(_owner.Token, withBrandToken.Token);

        var other = $"{ReviewPath(Guid.CreateVersion7(), _product)}/revisions/{id}";
        await _operator.RawGetAsync(other).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        await _operator.RawGetAsync($"{other}/images/{_product.ImageId}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        await _operator.PostAsync($"{other}/review", new { version = 1, reason = Reason }).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        await _operator.PostAsync($"{revision}/decide", new { version = 1, decision = "passed", status = "published" })
            .ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["1 review first_product"], await StatesAsync());
    }

    /// <summary>US-052-AC06, for a signed-in account that has neither permission.</summary>
    [Fact]
    public async Task ASignedInAccountWithoutThePermissionsIsDenied()
    {
        var id = await _owner.PublishListingAsync(_product);
        var revision = $"{_review}/revisions/{id}";
        await DatabaseFixture.ExecuteAsync(_database.App, "DELETE FROM identity.user_roles");

        foreach (var path in (string[])["listings", _review, revision, $"{revision}/images/{_product.ImageId}"])
            await _operator.RawGetAsync(path).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        await _operator.DecideListingAsync(_review, id, "passed").ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        await _operator.ReviewListingAsync(_review, id, 1, Reason).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");

        Assert.Equal(["review"], await QueryAsync("SELECT status FROM catalogue.listing_revisions"));
    }

    [Fact]
    public async Task TheQueueIsOldestFirstAndThePublishedListNewestFirst()
    {
        var other = await _owner.CompleteProductAsync();
        var older = await _owner.PublishListingAsync(_product);
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await _owner.PublishListingAsync(other);

        Assert.Equal([older, newer], await PagesAsync("review"));
        await _operator.DecideListingAsync(_review, older, "passed").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideListingAsync(ReviewPath(_brand, other), newer, "passed").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([newer, older], await PagesAsync("published"));
        await _operator.RawGetAsync("listings?filter=refused").ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");

        async Task<Guid[]> PagesAsync(string filter)
        {
            var first = await _operator.GetAsync($"listings?filter={filter}&limit=1");
            var next = await _operator.GetAsync($"listings?filter={filter}&limit=1&cursor={first.Text("nextCursor")}");
            Assert.Null(next.Text("nextCursor"));
            return [.. new[] { first, next }.Select(page =>
                Assert.Single(page.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid())];
        }
    }

    /// <summary>Saves another title. <paramref name="edits"/> is how often the complete draft was edited before.</summary>
    private Task EditAsync(string title, int edits) => _owner.PutAsync(_product.Path,
        _product.Edit with { Version = _product.Version + edits, Title = title }).ExpectAsync(HttpStatusCode.OK);

    private Task<Guid> PublishAsync(int edits) =>
        _owner.PublishListingAsync(_product with { Edit = _product.Edit with { Version = _product.Version + edits } });

    /// <summary>Number, status and cause of every version, as operators see them.</summary>
    private async Task<IEnumerable<string>> StatesAsync() =>
        (await _operator.GetAsync(_review)).GetProperty("revisions").EnumerateArray().Select(row =>
            $"{row.GetProperty("number").GetInt32()} {row.Text("status")} {row.Text("reviewCause")}".TrimEnd());

    private async Task<IEnumerable<Guid>> ListedAsync(string filter) =>
        (await _operator.GetAsync($"listings?filter={filter}")).GetProperty("items").EnumerateArray()
            .Select(row => row.GetProperty("id").GetGuid());

    /// <summary>One of the two must succeed. Returns the code that the other got.</summary>
    private static async Task<string?> RefusedOfAsync(params Task<HttpResponseMessage>[] actions)
    {
        var answers = await Task.WhenAll(actions);
        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        var refused = await answers.Single(answer => answer.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
        foreach (var answer in answers)
            answer.Dispose();
        return refused.Text("code");
    }

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(_database.App, sql);
}
