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
    private const string Address = ChannelAddress;
    private const string Second = "https://second.example.com/";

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
        (_brand, _, _owner) = await _api.BrandWithOwnerAsync(Database, _operator, "owner@example.test");
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-014-AC01.</summary>
    [Fact]
    public async Task AnAddedChannelIsLiveWithoutAnOperator()
    {
        await ApprovedAsync();

        var added = await _owner.ExpectAsync(HttpStatusCode.OK, "channels", new { type = "website", address = "https://Shop.example.com#top" });

        Assert.Equal("live", added.Text("status"));
        Assert.Equal((Address, "live", null), Facts(await ChannelAsync(_owner)));
        Assert.Equal([Address], await PublicAsync());
        Assert.Empty(await WaitingAsync());
        Assert.Equal(["brand_user channel.added success"], await AuditAsync(added.GetProperty("id").GetGuid()));
        Assert.Empty(await EventsAsync());
    }

    /// <summary>US-014-AC02. An operator can pass it all the same.</summary>
    [Fact]
    public async Task TheAddressOfAnotherBrandGoesToReview()
    {
        await ApprovedAsync();
        await _owner.AddChannelAsync();
        var (other, _, stranger) = await OtherBrandAsync();

        var channel = await stranger.AddChannelAsync();

        Assert.Equal((Address, "review", "duplicate_address"), Facts(await ChannelAsync(stranger)));
        Assert.Equal([Address], await PublicAsync());
        Assert.Equal([$"channel {other}"], await WaitingAsync());
        Assert.Equal(["channel_submitted"], await EventsAsync());
        var shown = await _operator.ChannelAsync(other, channel);
        Assert.Equal(_brand, Assert.Single(shown.GetProperty("otherBrands").EnumerateArray()).GetProperty("id").GetGuid());

        await _operator.DecideChannelAsync(other, channel, "passed").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal("live", (await ChannelAsync(stranger)).Text("status"));
        Assert.Equal([Address], await PublicAsync());
        Assert.Empty(await WaitingAsync());
    }

    /// <summary>US-014-AC03. Saving the same address changes nothing.</summary>
    [Fact]
    public async Task AnotherAddressIsLiveAtOnceUnderTheSameId()
    {
        await ApprovedAsync();
        var channel = await _owner.AddChannelAsync();
        await ChangedAsync(channel, "https://SHOP.example.com");
        Assert.Equal(1, (await _operator.ChannelAsync(_brand, channel)).GetProperty("version").GetInt32());

        await ChangedAsync(channel, Second);

        Assert.Equal((Second, "live", null), Facts(await ChannelAsync(_owner)));
        Assert.Equal(channel, (await ChannelAsync(_owner)).GetProperty("id").GetGuid());
        Assert.Equal([Second], await PublicAsync());

        var (_, _, stranger) = await OtherBrandAsync();
        await stranger.AddChannelAsync("https://taken.example.com/");
        await ChangedAsync(channel, "https://taken.example.com/");
        Assert.Equal("duplicate_address", (await ChannelAsync(_owner)).Text("reviewCause"));
        Assert.Empty(await PublicAsync());
    }

    /// <summary>US-014-AC04.</summary>
    [Fact]
    public async Task AChannelInReviewIsHiddenUntilItPassesAndTheOwnerSeesTheReasons()
    {
        await ApprovedAsync();
        var channel = await _owner.AddChannelAsync();
        await _operator.ReviewChannelAsync(_brand, channel, "short").ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        await _operator.ReviewChannelAsync(_brand, channel, Reason).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await PublicAsync());
        var reviewed = await ChannelAsync(_owner);
        Assert.Equal((Address, "review", "operator"), Facts(reviewed));
        Assert.Equal(Reason, reviewed.Text("reviewReason"));
        await _operator.ReviewChannelAsync(_brand, channel, Reason).ExpectAsync(HttpStatusCode.Conflict, "channel_not_live");

        await _operator.DecideChannelAsync(_brand, channel, "refused", "Synthetic refusal").ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await PublicAsync());
        Assert.Empty(await WaitingAsync());
        var refused = await ChannelAsync(_owner);
        Assert.Equal(("refused", "Synthetic refusal"), (refused.Text("status"), refused.Text("decisionReason")));

        await ChangedAsync(channel, Second);
        await _operator.DecideChannelAsync(_brand, channel, "passed", Reason).ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        await _operator.DecideChannelAsync(_brand, channel, "passed").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal([Second], await PublicAsync());
        Assert.Equal(
            [
                "brand_user channel.added success", "brand_user channel.changed success", "operator channel.decided success",
                "operator channel.decided success", "operator channel.review_started success"
            ],
            await AuditAsync(channel));
        Assert.Empty(await QueryAsync("SELECT 'found' FROM audit.records r WHERE r::text ~ 'Synthetic re|example.com'"));
    }

    /// <summary>US-014-AC05, and the limit of ten.</summary>
    [Fact]
    public async Task UnsafeAddressesAndAnEleventhChannelAreRefused()
    {
        foreach (var (type, address) in new[] { ("website", "http://shop.example.com/"), ("facebook", Address), ("shop", Address) })
            await _owner.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", "channels", new { type, address });
        var channel = await _owner.AddChannelAsync();
        await _owner.PutAsync($"channels/{channel}", new { address = "https://203.0.113.7/" })
            .ExpectAsync(HttpStatusCode.BadRequest, "validation_failed");
        for (var number = 2; number <= 10; number++)
            await _owner.AddChannelAsync($"{Address}{number}");

        await _owner.RefusedAsync(HttpStatusCode.Conflict, "channel_limit", "channels", new { type = "website", address = Address });

        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.AddChannelAsync();
    }

    /// <summary>US-014-AC06. Passing an address clears its review.</summary>
    [Fact]
    public async Task AReviewCannotBeAvoidedWithAnotherAddressOrANewChannel()
    {
        var channel = await _owner.AddChannelAsync();
        await _operator.ReviewChannelAsync(_brand, channel, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await ChangedAsync(channel, Second);
        Assert.Equal((Second, "review", "open_review"), Facts(await ChannelAsync(_owner)));
        await _operator.DecideChannelAsync(_brand, channel, "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);

        // Both addresses need a review now, and neither passed.
        foreach (var address in (string[])[Address, Second])
        {
            await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);
            Assert.Empty(await WaitingAsync());
            channel = await _owner.AddChannelAsync(address);
            Assert.Equal((address, "review", "open_review"), Facts(await ChannelAsync(_owner)));
        }

        await _operator.DecideChannelAsync(_brand, channel, "passed").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.AddChannelAsync(Second);
        Assert.Equal("live", (await ChannelAsync(_owner)).Text("status"));
    }

    /// <summary>US-014-AC07.</summary>
    [Fact]
    public async Task OnlyOneOfTwoBrandsGetsAnAddressAtOnceAndOnlyTheFirstDecisionCounts()
    {
        var (other, _, stranger) = await OtherBrandAsync();
        var second = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));

        var added = await Task.WhenAll(_owner.AddChannelAsync(), stranger.AddChannelAsync());

        var channels = new[] { await ChannelAsync(_owner), await ChannelAsync(stranger) };
        Assert.Equal(["live", "review"], channels.Select(item => item.Text("status")).Order());
        var (brand, channel) = channels[0].Text("status") == "review" ? (_brand, added[0]) : (other, added[1]);

        var answers = await Task.WhenAll(
            _operator.DecideChannelAsync(brand, channel, "passed"),
            // The version that both saw.
            second.PostAsync($"brands/{brand}/channels/{channel}/decide", new { version = 1, decision = "refused", reason = Reason }));

        Assert.Equal([HttpStatusCode.NoContent, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        await Task.FromResult(answers.Single(answer => answer.StatusCode == HttpStatusCode.Conflict)).ExpectAsync(HttpStatusCode.Conflict, "channel_changed");
        answers.Single(answer => answer.StatusCode != HttpStatusCode.Conflict).Dispose();
    }

    [Fact]
    public async Task APauseStopsChangesAndDecisionsButNotReviewsAndRemoval()
    {
        await ApprovedAsync();
        var channel = await _owner.AddChannelAsync();
        await _operator.PauseAsync("brand_onboarding", _brand);

        await _owner.RefusedAsync(HttpStatusCode.Forbidden, "activity_unavailable", "channels", new { type = "website", address = Second });
        await _owner.PutAsync($"channels/{channel}", new { address = Second }).ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");
        Assert.Equal([Address], await PublicAsync());
        await _operator.ReviewChannelAsync(_brand, channel, Reason).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await PublicAsync());
        await _operator.DecideChannelAsync(_brand, channel, "passed").ExpectAsync(HttpStatusCode.Forbidden, "activity_unavailable");

        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Empty(await WaitingAsync());
        Assert.Empty((await _owner.GetAsync("channels")).EnumerateArray());
        await _owner.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
    }

    [Fact]
    public async Task AChannelOfAnotherBrandDoesNotExist()
    {
        var (other, _, stranger) = await OtherBrandAsync();
        var channel = await _owner.AddChannelAsync();

        Assert.Empty((await stranger.GetAsync("channels")).EnumerateArray());
        await stranger.PutAsync($"channels/{channel}", new { address = Second }).ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
        await stranger.DeleteAsync($"channels/{channel}").ExpectAsync(HttpStatusCode.NotFound, "channel_unknown");
        var foreign = $"brands/{other}/channels/{channel}";
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"{foreign}/review", new { version = 1, reason = Reason });
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "channel_unknown", $"{foreign}/decide", new { version = 1, decision = "passed" });
        Assert.Equal((Address, "live", null), Facts(await ChannelAsync(_owner)));
    }

    /// <summary>US-013-AC01, AC02 and AC03. Channels and the approval do not need each other.</summary>
    [Fact]
    public async Task ThePreviewShowsOnlyLiveChannelsOfAnApprovedBrand()
    {
        var channel = await _owner.AddChannelAsync();
        Assert.Equal(JsonValueKind.Null, (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").ValueKind);
        await ApprovedAsync();
        await _owner.ExpectAsync(HttpStatusCode.NoContent, Draft);
        var draft = Details();
        draft["publicName"] = "Unapproved name";
        await _owner.SaveDetailsAsync(draft).ExpectAsync(HttpStatusCode.NoContent);
        foreach (var address in (string[])["https://refused.example.com/", "https://waiting.example.com/"])
            await _operator.ReviewChannelAsync(_brand, await _owner.AddChannelAsync(address), Reason).ExpectAsync(HttpStatusCode.NoContent);
        var refused = (await _owner.GetAsync("channels")).EnumerateArray()
            .Single(item => item.Text("address") == "https://refused.example.com/").GetProperty("id").GetGuid();
        await _operator.DecideChannelAsync(_brand, refused, "refused", Reason).ExpectAsync(HttpStatusCode.NoContent);

        foreach (var preview in new[]
                 {
                     await _owner.GetAsync("verification/public-preview"), await _operator.GetAsync($"brands/{_brand}/public-preview")
                 })
        {
            var facts = preview.GetProperty("facts");
            Assert.Equal("Synthetic Coffee", facts.Text("publicName"));
            Assert.Equal(JsonValueKind.Null, facts.GetProperty("address").ValueKind);
            var shown = Assert.Single(facts.GetProperty("channels").EnumerateArray());
            Assert.Equal(["id", "type", "address"], shown.EnumerateObject().Select(field => field.Name));
            Assert.Equal(channel, shown.GetProperty("id").GetGuid());
            Assert.Equal(("website", Address), (shown.Text("type"), shown.Text("address")));
        }

        await _operator.ExpectAsync(HttpStatusCode.NoContent, $"brands/{_brand}/verification/withdraw", new { reason = Reason });
        Assert.Equal(JsonValueKind.Null, (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").ValueKind);
        Assert.Equal("live", (await _operator.ChannelAsync(_brand, channel)).Text("status"));
    }

    private async Task ApprovedAsync()
    {
        await _owner.CompleteDraftAsync();
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
    }

    private Task<(Guid Brand, Operator Account, AdminBrowser Owner)> OtherBrandAsync() =>
        _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");

    private async Task ChangedAsync(Guid channel, string address) =>
        await _owner.PutAsync($"channels/{channel}", new { address }).ExpectAsync(HttpStatusCode.NoContent);

    private static async Task<JsonElement> ChannelAsync(AdminBrowser owner) =>
        Assert.Single((await owner.GetAsync("channels")).EnumerateArray());

    private static (string? Address, string? Status, string? Cause) Facts(JsonElement channel) =>
        (channel.Text("address"), channel.Text("status"), channel.Text("reviewCause"));

    private async Task<IEnumerable<string>> WaitingAsync() =>
        (await _operator.GetAsync("reviews")).GetProperty("items").EnumerateArray()
            .Select(item => $"{item.Text("kind")} {item.Text("brandId")}");

    private async Task<IEnumerable<string?>> PublicAsync() =>
        (await _owner.GetAsync("verification/public-preview")).GetProperty("facts").GetProperty("channels").EnumerateArray()
            .Select(item => item.Text("address"));

    private Task<IReadOnlyList<string>> AuditAsync(Guid channel) => QueryAsync($"""
        SELECT concat_ws(' ', actor_type, action, outcome) FROM audit.records
        WHERE target_type = 'channel' AND target_id = '{channel}' AND scope_id = '{_brand}' ORDER BY 1
        """);

    /// <summary>The events about channels.</summary>
    private Task<IReadOnlyList<string>> EventsAsync() => QueryAsync(
        "SELECT split_part(type, '.', 2) FROM seller.outbox_messages WHERE type LIKE 'seller.channel%' ORDER BY 1");

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
