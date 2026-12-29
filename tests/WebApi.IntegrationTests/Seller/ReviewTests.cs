using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-011, US-012 and the approved facts of US-013: from a submission to an approval and its end.</summary>
public sealed class ReviewTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the owner";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private Operator _operatorAccount = null!;
    private AdminBrowser _operator = null!;
    private Operator _ownerAccount = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    private string Verification => $"brands/{_brand}/verification";

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operatorAccount = await _api.EnrolledAsync();
        _operator = await _api.SignedInAsync(_operatorAccount);
        (_brand, _ownerAccount, _owner) = await _api.BrandWithOwnerAsync(Database, _operator, "owner@example.test");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-011-AC01, AC06 and US-013-AC02.</summary>
    [Fact]
    public async Task AnApprovalMakesTheSubmittedFactsAndScopeCountForTwelveMonths()
    {
        await SubmittedAsync();
        Assert.Null(await FactsAsync());
        Assert.Null(await VerifiedAsync());

        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);

        var verified = await VerifiedAsync();
        Assert.NotNull(verified);
        Assert.Equal(["coffee", "tea"], verified.Facts.Categories);
        Assert.Equal(["maker"], verified.Facts.Roles);
        Assert.Equal(_api.Clock.GetUtcNow().AddMonths(12), verified.ValidUntil, TimeSpan.FromSeconds(1));
        var facts = await FactsAsync();
        Assert.Equal(("Synthetic Coffee", "District", "Province"),
            (facts!.Value.Text("publicName"), facts.Value.Text("district"), facts.Value.Text("province")));
        // Neither the owner's preview nor the operator's shows what stays private.
        foreach (var preview in new[]
                 {
                     await _owner.GetAsync("verification/public-preview"), await _operator.GetAsync($"brands/{_brand}/public-preview")
                 })
        {
            Assert.Equal(facts.Value.GetRawText(), preview.GetProperty("facts").GetRawText());
            foreach (var hidden in (string[])["1 Synthetic Road", "0100000000001", "Synthetic Contact", "contact@example.test", "identity"])
                Assert.DoesNotContain(hidden, preview.GetRawText(), StringComparison.Ordinal);
        }

        var approval = (await _owner.GetAsync("verification")).GetProperty("approval");
        Assert.Equal((1, "valid"), (approval.GetProperty("number").GetInt32(), approval.Text("status")));
        Assert.Equal([$"operator submission {_brand} {_operatorAccount.Email} submitted approved"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, scope_id, email, changes->'status'->>'from', changes->'status'->>'to')
            FROM audit.records JOIN identity.users ON users.id::text = actor_id WHERE action = 'verification.decided'
            """));
    }

    /// <summary>US-011-AC02 and US-012-AC01, AC02, AC03.</summary>
    [Fact]
    public async Task AChangeAfterApprovalCountsOnlyOnceItIsApprovedAndHistoryIsKept()
    {
        await ApprovedAsync();
        var changed = Details();
        (changed["categories"], changed["addressLine"], changed["fullAddressIsPublic"]) =
            ((string[])["coffee", "matcha"], "2 Synthetic Road", true);

        await ResubmitAsync(changed);
        Assert.Equal(["coffee", "tea"], (await VerifiedAsync())!.Facts.Categories);

        await _operator.DecideAsync(_brand, "correction_required", Reason).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(["coffee", "tea"], (await VerifiedAsync())!.Facts.Categories);
        var shown = await _owner.GetAsync("verification");
        var decision = shown.GetProperty("latestDecision");
        Assert.Equal((2, "correction_required", Reason),
            (decision.GetProperty("number").GetInt32(), decision.Text("status"), decision.Text("reason")));
        Assert.Equal("valid", shown.GetProperty("approval").Text("status"));

        changed["addressLine"] = "3 Synthetic Road";
        await ResubmitAsync(changed);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);

        var facts = (await VerifiedAsync())!.Facts;
        Assert.Equal(["coffee", "matcha"], facts.Categories);
        Assert.Equal(new PublicBrandAddress("3 Synthetic Road", "Subdistrict", "10000"), facts.Address);
        var history = await _operator.GetAsync(Verification);
        Assert.Equal(3, history.GetProperty("approvedNumber").GetInt32());
        Assert.Equal(
            ["3 approved valid 3 Synthetic Road 2", $"2 correction_required {Reason} 2 Synthetic Road 2", "1 approved replaced 1 Synthetic Road 2"],
            history.GetProperty("submissions").EnumerateArray().Select(item => string.Join(' ', ((string?[])
            [
                item.GetProperty("number").GetRawText(), item.Text("status"), item.Text("decisionReason"),
                item.GetProperty("approval") is { ValueKind: JsonValueKind.Object } approval ? approval.Text("status") : null,
                item.GetProperty("details").Text("addressLine"), item.GetProperty("documents").GetArrayLength().ToString()
            ]).Where(part => part is not null))));
        Assert.All(history.GetProperty("submissions").EnumerateArray(), item => Assert.NotNull(item.Text("decidedBy")));
        Assert.Empty(await QueryAsync($"SELECT 'found' FROM audit.records r WHERE r::text LIKE '%{Reason}%'"));
    }

    /// <summary>US-011-AC03, for a document.</summary>
    [Fact]
    public async Task AnApprovalEndsWithTheFirstRequiredDocumentAndIsRefusedOnceOneHasExpired()
    {
        var expiry = ThaiToday().AddDays(3);
        await SubmittedAsync(expiry);
        Assert.Equal(expiry.ToString("O"), (await _operator.LatestSubmissionAsync(_brand)).Text("latestEndsOn"));
        await _operator.DecideAsync(_brand, "approved", endsOn: expiry.AddDays(1)).ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");

        _api.Clock.Advance(TimeSpan.FromDays(4));
        await SignInAgainAsync();
        Assert.Null((await _operator.LatestSubmissionAsync(_brand)).Text("latestEndsOn"));
        using var refused = await _operator.DecideAsync(_brand, "approved");

        var problem = await refused.ExpectAsync(HttpStatusCode.Conflict);
        Assert.Equal("evidence_expired", problem.Text("code"));
        Assert.Equal(["documents.identity", "documents.premises"],
            problem.GetProperty("errors").EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal));
        Assert.Null(await VerifiedAsync());
    }

    /// <summary>US-010-AC04 and US-011-AC03, for the agreement.</summary>
    [Fact]
    public async Task ANewAgreementKeepsTheApprovalButIsNeededForTheNextSubmissionAndApproval()
    {
        await ApprovedAsync();
        await ResubmitAsync(Details());
        await using var later = Database.ApiWithFiles(_server, _api.Clock, builder => builder.ConfigureTestServices(
            services => services.AddSingleton(new AgreementVersions(
                [.. AgreementVersions.Released.All, new(2, new(2027, 1, 1), AgreementVersion.FingerprintOf("Two"), false, "Two")]))));
        var administrator = await later.SignedInAsync(_operatorAccount);
        var owner = await later.SignedInAsync(_ownerAccount);

        Assert.NotNull(await VerifiedAsync(later));
        Assert.Equal([_brand], await ReviewedBrandsAsync(administrator, "agreement_missing"));
        await administrator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.Conflict, "agreement_required");
        // Asking for corrections does not need it.
        await administrator.DecideAsync(_brand, "correction_required", Reason).ExpectAsync(HttpStatusCode.NoContent);
        await owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.Conflict, "agreement_required");

        await owner.AcceptAgreementAsync();

        Assert.Empty(await ReviewedBrandsAsync(administrator, "agreement_missing"));
        await owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await administrator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>US-011-AC04.</summary>
    [Fact]
    public async Task OnlyTheFirstOfTwoDecisionsCounts()
    {
        await SubmittedAsync();
        var second = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));

        var answers = await Task.WhenAll(
            _operator.DecideAsync(_brand, "approved"), second.DecideAsync(_brand, "rejected", Reason));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        var refused = await answers.Single(answer => answer.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
        Assert.Equal("submission_decided", refused.Text("code"));
        Assert.Single(await QueryAsync("SELECT id::text FROM audit.records WHERE action = 'verification.decided'"));
        foreach (var answer in answers)
            answer.Dispose();
    }

    /// <summary>US-011-AC05 and US-013-AC03. A pause does not keep an approval in force.</summary>
    [Fact]
    public async Task AWithdrawnApprovalEndsAtOnceAlsoDuringAPause()
    {
        await ApprovedAsync();
        await ResubmitAsync(Details());
        await _operator.PauseAsync("brand_onboarding", _brand);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _operator.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", $"{Verification}/withdraw", new { reason = "Short" });

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"{Verification}/withdraw", new { reason = Reason });

        Assert.Null(await VerifiedAsync());
        Assert.Null(await FactsAsync());
        var shown = await _owner.GetAsync("verification");
        Assert.Equal(("withdrawn", Reason),
            (shown.GetProperty("approval").Text("status"), shown.GetProperty("approval").Text("endReason")));
        Assert.Equal("submitted", shown.GetProperty("inProgress").Text("status"));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "not_approved", $"{Verification}/withdraw", new { reason = Reason });
        Assert.Equal([$"operator approval {_brand}"], await QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_type, scope_id) FROM audit.records WHERE action = 'verification.withdrawn'"));
    }

    /// <summary>US-011-AC05, and an approval after one that ran out.</summary>
    [Fact]
    public async Task AnApprovalEndsOnTheDayThatTheOperatorChose()
    {
        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "approved", endsOn: ThaiToday().AddDays(10)).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([_brand], await ReviewedBrandsAsync(_operator, "approval_ending"));

        _api.Clock.Advance(TimeSpan.FromDays(11));
        await SignInAgainAsync();

        Assert.Null(await VerifiedAsync());
        Assert.Equal("expired", (await _owner.GetAsync("verification")).GetProperty("approval").Text("status"));
        Assert.Empty(await ReviewedBrandsAsync(_operator, "approval_ending"));

        await ResubmitAsync(Details());
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        Assert.NotNull(await VerifiedAsync());
        Assert.Empty(await ReviewedBrandsAsync(_operator, "approval_ending"));
    }

    /// <summary>US-011-AC07 and US-012-AC04.</summary>
    [Fact]
    public async Task AnOwnerCannotReviewOrDecideTheirOwnApproval()
    {
        await _owner.CompleteDraftAsync();
        await _owner.PostAsync($"{Draft}/submit", new
        {
            version = await _owner.DraftVersionAsync(), status = "approved", validUntil = "2030-01-01"
        }).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal("submitted", (await _owner.InProgressAsync()).Text("status"));
        Assert.Null(await VerifiedAsync());

        var submission = (await _operator.LatestSubmissionAsync(_brand)).Text("id");
        foreach (var path in (string[])["reviews", Verification, $"brands/{_brand}/public-preview"])
        {
            Assert.Equal(HttpStatusCode.Unauthorized,
                await _api.StatusWithTokenAsync(_owner.Token!, path, Area.Admin, Area.Admin));
        }

        var stranger = _api.Browser();
        await stranger.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required",
            $"{Verification}/submissions/{submission}/decide", new { version = 1, decision = "approved" });
        Assert.Equal("submitted", (await _owner.InProgressAsync()).Text("status"));
    }

    [Fact]
    public async Task OperatorsSeeAndOpenOnlyWhatThisBrandSubmitted()
    {
        var (file, _) = await _owner.CompleteDraftAsync();
        Assert.Empty((await _operator.GetAsync(Verification)).GetProperty("submissions").EnumerateArray());
        await _operator.RawGetAsync($"{Verification}/files/{file}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        var (other, _, _) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        var submission = await _operator.LatestSubmissionAsync(_brand);
        var decision = new { version = submission.GetProperty("version").GetInt32(), decision = "approved" };

        await _operator.RawGetAsync($"brands/{other}/verification/files/{file}").ExpectAsync(HttpStatusCode.NotFound, "file_unknown");
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "submission_unknown",
            $"brands/{other}/verification/submissions/{submission.Text("id")}/decide", decision);
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "submission_unknown",
            $"{Verification}/submissions/{Guid.CreateVersion7()}/decide", decision);
        await _operator.RawGetAsync($"brands/{Guid.CreateVersion7()}/verification").ExpectAsync(HttpStatusCode.NotFound, "brand_unknown");
        await _operator.RawGetAsync($"brands/{Guid.CreateVersion7()}/public-preview").ExpectAsync(HttpStatusCode.NotFound, "brand_unknown");
        Assert.Empty(await OpeningsAsync());

        using var download = await _operator.RawGetAsync($"{Verification}/files/{file}");

        Assert.Equal(PdfWith("Synthetic"), await download.Content.ReadAsByteArrayAsync(CancellationToken));
        Assert.Equal("attachment", download.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Equal([$"operator {file} {_brand}"], await OpeningsAsync());

        Task<IReadOnlyList<string>> OpeningsAsync() => QueryAsync(
            "SELECT concat_ws(' ', actor_type, target_id, scope_id) FROM audit.records WHERE action = 'evidence.opened'");
    }

    [Fact]
    public async Task WaitingSubmissionsAreListedOldestFirstInPages()
    {
        var (second, _, other) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        await SubmittedAsync();
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await other.CompleteDraftAsync();
        Assert.Equal([_brand], await ReviewedBrandsAsync(_operator, "waiting"));
        await other.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);

        var first = await _operator.GetAsync("reviews?limit=1");
        var next = await _operator.GetAsync($"reviews?limit=1&cursor={first.Text("nextCursor")}");

        Assert.Equal(_brand, Assert.Single(first.GetProperty("items").EnumerateArray()).GetProperty("brandId").GetGuid());
        Assert.Equal(second, Assert.Single(next.GetProperty("items").EnumerateArray()).GetProperty("brandId").GetGuid());
        Assert.Null(next.Text("nextCursor"));
        await _operator.RawGetAsync("reviews?filter=all").ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
    }

    private async Task SubmittedAsync(DateOnly? documentsExpireOn = null)
    {
        await _owner.CompleteDraftAsync();
        if (documentsExpireOn is { } day)
            await _owner.SaveDocumentsAsync(day).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
    }

    private async Task ApprovedAsync()
    {
        await SubmittedAsync();
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>Starts a copy of the last version, changes it and submits it.</summary>
    private async Task ResubmitAsync(Dictionary<string, object?> details)
    {
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await _owner.SaveDetailsAsync(details).ExpectAsync(HttpStatusCode.NoContent);
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>Sessions end long before approvals do.</summary>
    private async Task SignInAgainAsync() =>
        (_operator, _owner) = (await _api.SignedInAsync(_operatorAccount), await _api.SignedInAsync(_ownerAccount));

    private DateOnly ThaiToday() => DateOnly.FromDateTime(_api.Clock.GetUtcNow().UtcDateTime.AddHours(7));

    /// <summary>The answer that other modules get.</summary>
    private async Task<VerifiedBrand?> VerifiedAsync(AdminApi? api = null)
    {
        using var scope = (api ?? _api).Services.CreateScope();
        return await scope.ServiceProvider.GetRequiredService<IVerifiedBrands>().FindAsync(_brand, CancellationToken);
    }

    private async Task<JsonElement?> FactsAsync() =>
        (await _owner.GetAsync("verification/public-preview")).GetProperty("facts") is { ValueKind: JsonValueKind.Object } facts
            ? facts
            : null;

    private static async Task<IEnumerable<Guid>> ReviewedBrandsAsync(AdminBrowser administrator, string filter) =>
        (await administrator.GetAsync($"reviews?filter={filter}")).GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("brandId").GetGuid());

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
