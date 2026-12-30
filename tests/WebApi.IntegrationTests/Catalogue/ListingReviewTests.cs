using System.Globalization;
using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;
using static Origin.WebApi.IntegrationTests.Catalogue.Listings;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>
/// US-052 and US-053: from a submitted version to its approval, correction and end. Some tests change taxonomy terms,
/// which are not reset between tests, so each test has a fresh database.
/// </summary>
public sealed class ListingReviewTests(DatabaseFixture server) : IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the brand";

    private TestDatabase _database = null!;
    private AdminApi _api = null!;
    private Operator _operatorAccount = null!;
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
        _operatorAccount = await _api.EnrolledAsync();
        _operator = await _api.SignedInAsync(_operatorAccount);
        (_brand, _ownerAccount, _owner) = await _api.ApprovedSellerAsync(_database, _operator);
        _product = await _owner.CompleteProductAsync();
        _review = ReviewPath(_brand, _product);
    }

    public async ValueTask DisposeAsync()
    {
        await _api.DisposeAsync();
        await _database.DisposeAsync();
    }

    /// <summary>US-052-AC01 and US-053-AC03, for the last day.</summary>
    [Fact]
    public async Task AnApprovalCountsUntilTheDayThatTheOperatorChose()
    {
        var id = await _owner.SubmitListingAsync(_product);
        Assert.Equal([id], await ListedAsync("waiting"));
        var shown = await _operator.GetAsync($"{_review}/revisions/{id}");
        Assert.True(JsonElement.DeepEquals(await _owner.GetAsync($"{_product.Path}/revisions/{id}"), shown.GetProperty("content")));
        var rights = Assert.Single(shown.GetProperty("imageRights").EnumerateArray());
        Assert.Equal(_product.ImageId, rights.GetProperty("imageId").GetGuid());
        Assert.Equal([_ownerAccount.Email], await QueryAsync(
            $"SELECT email FROM identity.users WHERE id = '{rights.Text("confirmedBy")}'"));

        var latest = DateOnly.Parse((await _operator.GetAsync(_review)).Text("latestEndsOn")!, CultureInfo.InvariantCulture);
        await _operator.DecideListingAsync(_review, id, "approved", endsOn: latest.AddDays(1))
            .ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        await _operator.PostAsync($"{_review}/revisions/{id}/decide", new { version = 2, decision = "approved" })
            .ExpectAsync(HttpStatusCode.Conflict, "listing_changed");
        await _operator.DecideListingAsync(_review, id, "approved", endsOn: ThaiToday().AddDays(10))
            .ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["1 approved valid"], await StatesAsync());
        Assert.True((await _owner.GetAsync("products"))[0].GetProperty("hasValidApproval").GetBoolean());
        Assert.True((await _owner.GetAsync(_product.Path)).GetProperty("canEdit").GetBoolean());
        Assert.Empty(await ListedAsync("waiting"));
        Assert.Equal([id], await ListedAsync("ending"));
        Assert.Equal([$"operator listing {id} {_brand} submitted approved"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_id, changes->'status'->>'from', changes->'status'->>'to')
            FROM audit.records WHERE action = 'listing.decided'
            """));

        _api.Clock.Advance(TimeSpan.FromDays(11));
        await SignInAgainAsync();
        Assert.Equal(["1 approved expired"], await StatesAsync());
        Assert.False((await _owner.GetAsync("products"))[0].GetProperty("hasValidApproval").GetBoolean());
        Assert.Empty(await ListedAsync("ending"));
        await WithdrawAsync(id).ExpectAsync(HttpStatusCode.Conflict, "listing_not_approved");
    }

    /// <summary>US-052-AC02, US-053-AC01 and US-053-AC02.</summary>
    [Fact]
    public async Task AnApprovedVersionStaysAsItWasWhileTheBrandCorrectsAndSubmitsAgain()
    {
        var first = await _owner.SubmitListingAsync(_product);
        await _operator.DecideListingAsync(_review, first, "approved").ExpectAsync(HttpStatusCode.NoContent);
        var approved = await _owner.GetAsync($"{_product.Path}/revisions/{first}");
        var image = $"revisions/{first}/images/{_product.ImageId}";
        using var original = await _owner.RawGetAsync($"{_product.Path}/images/{_product.ImageId}");
        var bytes = await original.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken);

        // The brand replaces the image and the title, and an operator corrects a label.
        await _owner.DeleteAsync($"{_product.Path}/images/{_product.ImageId}?version={_product.Version}")
            .ExpectAsync(HttpStatusCode.OK);
        var added = (await _owner.ExpectAsync(HttpStatusCode.OK, _product.Path + "/images",
            ImageTests.Upload(_product.Version + 1))).GetProperty("imageId").GetGuid();
        var edit = _product.Edit with
        {
            Version = _product.Version + 2, Title = "ชาแก้ไข", ImageIds = [added], CoverImageId = added
        };
        await _owner.PutAsync(_product.Path, edit).ExpectAsync(HttpStatusCode.OK);
        await _operator.PutAsync($"taxonomy/{_product.Edit.Tags[0]}", new { version = 1, label = "ชื่อใหม่", retired = false })
            .ExpectAsync(HttpStatusCode.OK);
        var second = await SubmitAsync(edit.Version + 1);
        await _operator.DecideListingAsync(_review, second, "correction_required", Reason).ExpectAsync(HttpStatusCode.NoContent);

        var review = (await _owner.GetAsync(_product.Path)).GetProperty("review");
        Assert.Equal(("correction_required", Reason), (review.Text("status"), review.Text("reason")));
        await _owner.PutAsync(_product.Path, edit with { Version = edit.Version + 1, Title = "ชาแก้ไขอีกครั้ง" })
            .ExpectAsync(HttpStatusCode.OK);
        var third = await SubmitAsync(edit.Version + 2);
        await _operator.DecideListingAsync(_review, third, "rejected", Reason).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["3 rejected", "2 correction_required", "1 approved valid"], await StatesAsync());
        var history = (await _owner.GetAsync(_product.Path + "/revisions")).EnumerateArray().ToArray();
        Assert.Equal([Reason, Reason, null], history.Select(row => row.Text("reason")));
        Assert.Equal("ชาแก้ไข", (await _owner.GetAsync($"{_product.Path}/revisions/{second}")).Text("title"));
        Assert.True(JsonElement.DeepEquals(approved, await _owner.GetAsync($"{_product.Path}/revisions/{first}")));
        Assert.True((await _owner.GetAsync("products"))[0].GetProperty("hasValidApproval").GetBoolean());
        foreach (var opening in new[] { _owner.RawGetAsync($"{_product.Path}/{image}"), _operator.RawGetAsync($"{_review}/{image}") })
        {
            using var opened = await opening;
            Assert.Equal(bytes, await opened.Content.ReadAsByteArrayAsync(TestContext.Current.CancellationToken));
            Assert.True(opened.Headers.CacheControl!.NoStore);
        }
        Assert.Empty(await QueryAsync($"SELECT 'found' FROM audit.records r WHERE r::text LIKE '%{Reason}%'"));
    }

    /// <summary>US-052-AC03 and US-053-AC03, for the brand's own approval.</summary>
    [Fact]
    public async Task ARetiredTermOrAnEndedBrandApprovalStopsAnApprovalButNotOtherDecisions()
    {
        var first = await _owner.SubmitListingAsync(_product);
        await _operator.DecideListingAsync(_review, first, "approved").ExpectAsync(HttpStatusCode.NoContent);
        var second = await _owner.SubmitListingAsync(_product);
        await _operator.PutAsync($"taxonomy/{_product.Edit.Tags[0]}", new { version = 1, label = "เลิกใช้", retired = true })
            .ExpectAsync(HttpStatusCode.OK);

        await _operator.DecideListingAsync(_review, second, "approved").ExpectAsync(HttpStatusCode.Conflict, "listing_term_retired");
        Assert.Equal(["2 submitted", "1 approved valid"], await StatesAsync());
        Assert.All((await _operator.GetAsync(_review)).GetProperty("revisions").EnumerateArray(), row =>
            Assert.Equal(_product.Edit.Tags[0], Assert.Single(row.GetProperty("retiredTerms").EnumerateArray()).GetProperty("id").GetGuid()));

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });
        await _operator.DecideListingAsync(_review, second, "approved")
            .ExpectAsync(HttpStatusCode.Conflict, "listing_brand_not_eligible");
        Assert.False((await _operator.GetAsync(_review)).GetProperty("brandIsEligible").GetBoolean());
        Assert.Equal(["2 submitted", "1 approved brand_not_eligible"], await StatesAsync());

        await _operator.DecideListingAsync(_review, second, "rejected", Reason).ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>US-052-AC04.</summary>
    [Fact]
    public async Task OnlyTheFirstOfTwoActionsCounts()
    {
        var colleague = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        var first = await _owner.SubmitListingAsync(_product);

        Assert.Equal("listing_decided", await RefusedOfAsync(
            _operator.DecideListingAsync(_review, first, "rejected", Reason),
            colleague.DecideListingAsync(_review, first, "correction_required", Reason)));

        var second = await _owner.SubmitListingAsync(_product);
        var code = await RefusedOfAsync(_operator.DecideListingAsync(_review, second, "rejected", Reason),
            _owner.PostAsync($"{_product.Path}/revisions/{second}/recall"));
        var status = (await _owner.GetAsync(_product.Path)).GetProperty("review").Text("status");
        Assert.Equal(status == "recalled" ? "listing_not_waiting" : "listing_decided", code);
        Assert.Equal(["1", "1"], await QueryAsync("""
            SELECT count(*)::text FROM audit.records WHERE action IN ('listing.decided', 'listing.recalled') GROUP BY target_id
            """));
    }

    /// <summary>US-052-AC05. A pause does not keep an approval in force.</summary>
    [Fact]
    public async Task AWithdrawnVersionNoLongerCountsAndOthersAreUnchanged()
    {
        var first = await _owner.SubmitListingAsync(_product);
        await _operator.DecideListingAsync(_review, first, "approved").ExpectAsync(HttpStatusCode.NoContent);
        var second = await _owner.SubmitListingAsync(_product);
        await _operator.DecideListingAsync(_review, second, "approved").ExpectAsync(HttpStatusCode.NoContent);
        var third = await _owner.SubmitListingAsync(_product);
        await _operator.PauseAsync("brand_onboarding", _brand);
        await _operator.DecideListingAsync(_review, third, "approved").ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");

        await WithdrawAsync(first).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal(["3 submitted", "2 approved valid", "1 approved withdrawn"], await StatesAsync());
        await WithdrawAsync(first).ExpectAsync(HttpStatusCode.Conflict, "listing_not_approved");
        await WithdrawAsync(third).ExpectAsync(HttpStatusCode.Conflict, "listing_not_approved");
        await _operator.ReopenAsync("brand_onboarding", 2, _brand);
        var shown = (await _owner.GetAsync(_product.Path + "/revisions"))[2].GetProperty("approval");
        Assert.Equal(("withdrawn", Reason), (shown.Text("state"), shown.Text("endReason")));
        Assert.Equal([$"operator {first} {_brand}"], await QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_id, scope_id) FROM audit.records WHERE action = 'listing.withdrawn'"));
    }

    /// <summary>US-052-AC06.</summary>
    [Fact]
    public async Task OnlyOperatorsReviewAndOnlyWhatThisBrandSubmitted()
    {
        await _operator.RawGetAsync(_review).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        var id = await _owner.SubmitListingAsync(_product);
        var revision = $"{_review}/revisions/{id}";
        foreach (var path in (string[])["listings", _review, revision, $"{revision}/images/{_product.ImageId}"])
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                await _api.StatusWithTokenAsync(_owner.Token!, path, Area.Admin, Area.Admin));
        }
        var withBrandToken = _api.Browser();
        withBrandToken.Receive($"{AdminApi.SessionCookieOf(Area.Admin)}={_owner.Token}; Path=/; Secure; HttpOnly");
        foreach (var action in (string[])["decide", "withdraw"])
        {
            await _api.Browser().RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", $"{revision}/{action}", new { });
            await withBrandToken.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", $"{revision}/{action}", new { });
        }
        Assert.Equal(_owner.Token, withBrandToken.Token);

        var other = $"{ReviewPath(Guid.CreateVersion7(), _product)}/revisions/{id}";
        await _operator.RawGetAsync(other).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        await _operator.RawGetAsync($"{other}/images/{_product.ImageId}").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        await _operator.PostAsync($"{other}/withdraw", new { reason = Reason }).ExpectAsync(HttpStatusCode.NotFound, "listing_unknown");
        await _operator.PostAsync($"{revision}/decide", new { version = 1, decision = "approved", status = "approved" })
            .ExpectAsync(HttpStatusCode.BadRequest);
        Assert.Equal(["1 submitted"], await StatesAsync());
    }

    /// <summary>US-052-AC06, for a signed-in account that has neither permission.</summary>
    [Fact]
    public async Task ASignedInAccountWithoutThePermissionsIsDenied()
    {
        var id = await _owner.SubmitListingAsync(_product);
        var revision = $"{_review}/revisions/{id}";
        await DatabaseFixture.ExecuteAsync(_database.App, "DELETE FROM identity.user_roles");

        foreach (var path in (string[])["listings", _review, revision, $"{revision}/images/{_product.ImageId}"])
            await _operator.RawGetAsync(path).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        await _operator.DecideListingAsync(_review, id, "approved").ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");
        await WithdrawAsync(id).ExpectAsync(HttpStatusCode.Forbidden, "permission_denied");

        Assert.Equal(["submitted"], await QueryAsync("SELECT status FROM catalogue.listing_revisions"));
    }

    [Fact]
    public async Task WaitingVersionsAreListedOldestFirstInPages()
    {
        var second = await _owner.CompleteProductAsync();
        var older = await _owner.SubmitListingAsync(_product);
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var newer = await _owner.SubmitListingAsync(second);

        var first = await _operator.GetAsync("listings?limit=1");
        var next = await _operator.GetAsync($"listings?limit=1&cursor={first.Text("nextCursor")}");

        Assert.Equal(older, Assert.Single(first.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Equal(newer, Assert.Single(next.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
        Assert.Null(next.Text("nextCursor"));
        await _operator.RawGetAsync("listings?filter=all").ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
    }

    private async Task<Guid> SubmitAsync(int version) =>
        (await _owner.ExpectAsync(HttpStatusCode.Created, _product.Path + "/submit", new { version })).GetProperty("id").GetGuid();

    private Task<HttpResponseMessage> WithdrawAsync(Guid revision) =>
        _operator.PostAsync($"{_review}/revisions/{revision}/withdraw", new { reason = Reason });

    /// <summary>Number, status and approval state of every version, as operators see them.</summary>
    private async Task<IEnumerable<string>> StatesAsync() =>
        (await _operator.GetAsync(_review)).GetProperty("revisions").EnumerateArray().Select(row =>
            $"{row.GetProperty("number").GetInt32()} {row.Text("status")}"
            + (row.GetProperty("approval") is { ValueKind: JsonValueKind.Object } approval ? " " + approval.Text("state") : ""));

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

    /// <summary>Sessions end long before approvals do.</summary>
    private async Task SignInAgainAsync() =>
        (_operator, _owner) = (await _api.SignedInAsync(_operatorAccount), await _api.SignedInAsync(_ownerAccount));

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(_database.App, sql);

    private DateOnly ThaiToday() => DateOnly.FromDateTime(_api.Clock.GetUtcNow().UtcDateTime.AddHours(7));
}
