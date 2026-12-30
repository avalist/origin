using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using static Origin.WebApi.IntegrationTests.Seller.Verifications;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-014, and the channels in the public facts of US-013.</summary>
public sealed class ChannelTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the owner";
    private const string Address = "https://shop.example.com/";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private Operator _operatorAccount = null!;
    private AdminBrowser _operator = null!;
    private Operator _ownerAccount = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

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

    /// <summary>US-014-AC01 and AC02.</summary>
    [Fact]
    public async Task OnlyTheCodeOfTheCheckVerifiesAChannelForTwelveMonths()
    {
        var channel = await AddedAsync(_owner, "https://Shop.example.com#top");
        var code = await CodeAsync(_owner, channel);
        Assert.Equal(code, await CodeAsync(_owner, channel));
        Assert.Matches("^CC-[A-Z0-9]{8}$", code);
        Assert.Empty(await WaitingAsync());
        await _owner.ExpectAsync(HttpStatusCode.NoContent, $"channels/{channel}/checks/submit");
        await _owner.RefusedAsync(HttpStatusCode.Conflict, "check_changed", $"channels/{channel}/checks/submit");
        Assert.Equal([$"channel {_brand}"], await WaitingAsync());

        // Operators must find the code themselves.
        var shown = await _operator.GetAsync($"brands/{_brand}/verification");
        Assert.DoesNotContain(code, shown.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(Address, Assert.Single(shown.GetProperty("channels").EnumerateArray()).Text("address"));

        await VerifyAsync(_brand, channel, "CC-WRONG222").ExpectAsync(HttpStatusCode.BadRequest, "channel_code_wrong");
        var waiting = await ChannelAsync(_owner);
        Assert.Equal(("waiting", code), (waiting.GetProperty("check").Text("status"), waiting.GetProperty("check").Text("code")));
        Assert.Equal(JsonValueKind.Null, waiting.GetProperty("verification").ValueKind);

        await VerifyAsync(_brand, channel, $" {code.ToLowerInvariant()} ").ExpectAsync(HttpStatusCode.NoContent);

        var verified = await ChannelAsync(_owner);
        Assert.Equal(JsonValueKind.Null, verified.GetProperty("check").ValueKind);
        Assert.Equal("verified", verified.GetProperty("verification").Text("status"));
        Assert.Equal(_api.Clock.GetUtcNow().AddMonths(12),
            verified.GetProperty("verification").GetProperty("validUntil").GetDateTimeOffset(), TimeSpan.FromSeconds(1));
        Assert.Empty(await WaitingAsync());
        Assert.Equal(
            [
                "brand_user channel.added success", "brand_user channel.check_submitted success",
                "operator channel.verified failed", "operator channel.verified success"
            ],
            await QueryAsync($"""
                SELECT concat_ws(' ', actor_type, action, outcome) FROM audit.records
                WHERE target_type = 'channel' AND target_id = '{channel}' AND scope_id = '{_brand}' ORDER BY 1
                """));
        Assert.Empty(await QueryAsync(
            $"SELECT 'found' FROM audit.records r WHERE r::text ~ '{code}|WRONG222|shop.example.com'"));
    }

    /// <summary>US-014-AC03.</summary>
    [Fact]
    public async Task AnotherAddressNeedsANewCheckWithANewCode()
    {
        await ApprovedAsync();
        var channel = await AddedAsync(_owner);
        await VerifiedAsync(_brand, _owner, channel);
        await _owner.PutAsync($"channels/{channel}", new { address = "https://SHOP.example.com" }).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([Address], await PublicAsync());
        var old = await WaitingCodeAsync(_owner, channel);
        var oldCheck = await CheckIdAsync(_brand, channel);

        await _owner.PutAsync($"channels/{channel}", new { address = "https://new.example.com/" }).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Empty(await PublicAsync());
        var changed = await ChannelAsync(_owner);
        Assert.Equal((JsonValueKind.Null, JsonValueKind.Null),
            (changed.GetProperty("verification").ValueKind, changed.GetProperty("check").ValueKind));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "check_changed",
            $"brands/{_brand}/channels/{channel}/checks/{oldCheck}/verify", new { code = old, foundAt = "Footer" });
        var code = await WaitingCodeAsync(_owner, channel);
        Assert.NotEqual(old, code);
        await VerifyAsync(_brand, channel, old).ExpectAsync(HttpStatusCode.BadRequest, "channel_code_wrong");
        await VerifyAsync(_brand, channel, code).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(["https://new.example.com/"], await PublicAsync());
    }

    /// <summary>US-014-AC04, for time and withdrawal. A pause does not keep a verification in force.</summary>
    [Fact]
    public async Task AVerificationEndsWithTimeOrAtOnceWhenItIsWithdrawn()
    {
        await ApprovedAsync();
        var channel = await AddedAsync(_owner);
        await VerifiedAsync(_brand, _owner, channel);
        _api.Clock.Advance(TimeSpan.FromDays(200));
        await SignInAgainAsync();
        // A new check changes nothing until it is decided, and a refused one ends nothing.
        await WaitingCodeAsync(_owner, channel);
        await _operator.PostAsync($"brands/{_brand}/channels/{channel}/checks/{await CheckIdAsync(_brand, channel)}/refuse",
            new { reason = Reason }).ExpectAsync(HttpStatusCode.NoContent);
        var refused = await ChannelAsync(_owner);
        Assert.Equal(("refused", Reason, "verified"),
            (refused.GetProperty("check").Text("status"), refused.GetProperty("check").Text("refusalReason"),
                refused.GetProperty("verification").Text("status")));
        Assert.Equal([Address], await PublicAsync());

        // Now two verifications count, and both must end.
        await VerifiedAsync(_brand, _owner, channel);
        Assert.Equal([Address], await PublicAsync());
        await _operator.PauseAsync("brand_onboarding", _brand);
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/channels/{channel}/withdraw", new { reason = Reason });

        Assert.Empty(await PublicAsync());
        var withdrawn = (await ChannelAsync(_owner)).GetProperty("verification");
        Assert.Equal(("withdrawn", Reason), (withdrawn.Text("status"), withdrawn.Text("withdrawalReason")));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "check_changed",
            $"brands/{_brand}/channels/{channel}/withdraw", new { reason = Reason });
    }

    /// <summary>US-014-AC04, for the end of the twelve months.</summary>
    [Fact]
    public async Task AVerificationRunsOutAfterTwelveMonths()
    {
        var channel = await AddedAsync(_owner);
        await VerifiedAsync(_brand, _owner, channel);

        _api.Clock.Advance(TimeSpan.FromDays(367));
        await SignInAgainAsync();
        // Approved only now, so that the approval is not what ends.
        await ApprovedAsync();

        Assert.Empty(await PublicAsync());
        Assert.Equal("expired", (await ChannelAsync(_owner)).GetProperty("verification").Text("status"));
    }

    /// <summary>US-014-AC04, for removal, and what a pause of onboarding stops.</summary>
    [Fact]
    public async Task APauseStopsChangesAndDecisionsButNotRemoval()
    {
        await ApprovedAsync();
        var channel = await AddedAsync(_owner);
        await VerifiedAsync(_brand, _owner, channel);
        var code = await WaitingCodeAsync(_owner, channel);
        await _operator.PauseAsync("brand_onboarding", _brand);

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "channels", new { type = "website", address = Address });
        await _owner.PutAsync($"channels/{channel}", new { address = "https://new.example.com/" })
            .ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", $"channels/{channel}/checks");
        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", $"channels/{channel}/checks/submit");
        await VerifyAsync(_brand, channel, code).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        Assert.Equal([Address], await PublicAsync());

        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Empty(await PublicAsync());
        Assert.Empty(await WaitingAsync());
        Assert.Empty((await _owner.GetAsync("channels")).EnumerateArray());
        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
    }

    /// <summary>US-014-AC05, and the limit of ten.</summary>
    [Fact]
    public async Task UnsafeAddressesAndAnEleventhChannelAreRefused()
    {
        foreach (var (type, address) in new[] { ("website", "http://shop.example.com/"), ("facebook", Address), ("shop", Address) })
            await _owner.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", "channels", new { type, address });
        var channel = await AddedAsync(_owner);
        await _owner.PutAsync($"channels/{channel}", new { address = "https://203.0.113.7/" })
            .ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        for (var number = 2; number <= 10; number++)
            await AddedAsync(_owner, $"{Address}{number}");

        await _owner.RefusedAsync(HttpStatusCode.Conflict, "channel_limit", "channels", new { type = "website", address = Address });

        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);
        await AddedAsync(_owner);
    }

    /// <summary>US-014-AC06.</summary>
    [Fact]
    public async Task OnlyOneBrandCanHaveAnAddressVerified()
    {
        var (other, _, stranger) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        var (own, theirs) = (await AddedAsync(_owner), await AddedAsync(stranger));
        var (code, theirCode) = (await WaitingCodeAsync(_owner, own), await WaitingCodeAsync(stranger, theirs));
        var second = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));

        var answers = await Task.WhenAll(
            VerifyAsync(_brand, own, code), VerifyAsync(other, theirs, theirCode, second));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        var refused = answers[0].StatusCode == HttpStatusCode.Conflict ? 0 : 1;
        Assert.Equal("channel_in_use", (await answers[refused].ExpectAsync(HttpStatusCode.Conflict)).Text("code"));
        foreach (var answer in answers)
            answer.Dispose();

        // The refused check still waits, and passes once the address is free.
        var first = refused == 0 ? (other, theirs) : (_brand, own);
        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{first.Item1}/channels/{first.Item2}/withdraw", new { reason = Reason });
        await (refused == 0 ? VerifyAsync(_brand, own, code) : VerifyAsync(other, theirs, theirCode))
            .ExpectAsync(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task AChannelOfAnotherBrandDoesNotExist()
    {
        var (other, _, stranger) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        var channel = await AddedAsync(_owner);
        var code = await WaitingCodeAsync(_owner, channel);
        var check = await CheckIdAsync(_brand, channel);

        Assert.Empty((await stranger.GetAsync("channels")).EnumerateArray());
        await stranger.PutAsync($"channels/{channel}", new { address = Address }).ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
        await stranger.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
        await stranger.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"channels/{channel}/checks");
        await stranger.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"channels/{channel}/checks/submit");
        var foreign = $"brands/{other}/channels/{channel}";
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"{foreign}/checks/{check}/verify", new { code, foundAt = "Footer" });
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"{foreign}/checks/{check}/refuse", new { reason = Reason });
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"{foreign}/withdraw", new { reason = Reason });
        Assert.Equal("waiting", (await ChannelAsync(_owner)).GetProperty("check").Text("status"));
    }

    /// <summary>US-013-AC01, AC02 and AC03. Channels and the approval do not need each other.</summary>
    [Fact]
    public async Task ThePreviewShowsOnlyVerifiedChannelsOfAnApprovedBrand()
    {
        var channel = await AddedAsync(_owner);
        await VerifiedAsync(_brand, _owner, channel);
        Assert.Equal(JsonValueKind.Null, (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").ValueKind);
        await ApprovedAsync();
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        var draft = Details();
        draft["publicName"] = "Unapproved name";
        await _owner.SaveDetailsAsync(draft).ExpectAsync(HttpStatusCode.NoContent);
        var refused = await AddedAsync(_owner, "https://refused.example.com/");
        await WaitingCodeAsync(_owner, refused);
        await _operator.ExpectAsync(HttpStatusCode.NoContent,
            $"brands/{_brand}/channels/{refused}/checks/{await CheckIdAsync(_brand, refused)}/refuse", new { reason = Reason });
        await WaitingCodeAsync(_owner, await AddedAsync(_owner, "https://waiting.example.com/"));

        foreach (var preview in new[]
                 {
                     await _owner.GetAsync("verification/public-preview"), await _operator.GetAsync($"brands/{_brand}/public-preview")
                 })
        {
            var facts = preview.GetProperty("facts");
            Assert.Equal("Synthetic Coffee", facts.Text("publicName"));
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("address").ValueKind);
            var shown = Assert.Single(facts.GetProperty("channels").EnumerateArray());
            Assert.Equal(["id", "type", "address", "checkedAt"], shown.EnumerateObject().Select(field => field.Name));
            Assert.Equal(channel, shown.GetProperty("id").GetGuid());
            Assert.Equal(("website", Address), (shown.Text("type"), shown.Text("address")));
        }

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });
        Assert.Equal(JsonValueKind.Null, (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").ValueKind);
        Assert.Equal("verified",
            (await _owner.GetAsync("channels")).EnumerateArray()
                .Single(item => item.GetProperty("id").GetGuid() == channel).GetProperty("verification").Text("status"));
    }

    private async Task ApprovedAsync()
    {
        await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }

    private static async Task<Guid> AddedAsync(AdminBrowser owner, string address = Address) =>
        (await owner.ExpectAsync(HttpStatusCode.OK, "channels", new { type = "website", address })).GetProperty("id").GetGuid();

    private static async Task<string> CodeAsync(AdminBrowser owner, Guid channel) =>
        (await owner.ExpectAsync(HttpStatusCode.OK, $"channels/{channel}/checks")).Text("code")!;

    /// <summary>Gets a code and asks for the check.</summary>
    private static async Task<string> WaitingCodeAsync(AdminBrowser owner, Guid channel)
    {
        var code = await CodeAsync(owner, channel);
        await owner.ExpectAsync(HttpStatusCode.NoContent, $"channels/{channel}/checks/submit");
        return code;
    }

    private async Task VerifiedAsync(Guid brand, AdminBrowser owner, Guid channel) =>
        await VerifyAsync(brand, channel, await WaitingCodeAsync(owner, channel)).ExpectAsync(HttpStatusCode.NoContent);

    private async Task<HttpResponseMessage> VerifyAsync(Guid brand, Guid channel, string code, AdminBrowser? administrator = null) =>
        await (administrator ?? _operator).PostAsync(
            $"brands/{brand}/channels/{channel}/checks/{await CheckIdAsync(brand, channel)}/verify", new { code, foundAt = "Footer" });

    private async Task<Guid> CheckIdAsync(Guid brand, Guid channel) =>
        (await _operator.GetAsync($"brands/{brand}/verification")).GetProperty("channels").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == channel).GetProperty("check").GetProperty("id").GetGuid();

    private static async Task<JsonElement> ChannelAsync(AdminBrowser owner) =>
        Assert.Single((await owner.GetAsync("channels")).EnumerateArray());

    private async Task<IEnumerable<string>> WaitingAsync() =>
        (await _operator.GetAsync("reviews")).GetProperty("items").EnumerateArray()
            .Select(item => $"{item.Text("kind")} {item.Text("brandId")}");

    private async Task<IEnumerable<string?>> PublicAsync() =>
        (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").GetProperty("channels").EnumerateArray()
            .Select(item => item.Text("address"));

    /// <summary>Sessions end long before verifications do.</summary>
    private async Task SignInAgainAsync() =>
        (_operator, _owner) = (await _api.SignedInAsync(_operatorAccount), await _api.SignedInAsync(_ownerAccount));

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
