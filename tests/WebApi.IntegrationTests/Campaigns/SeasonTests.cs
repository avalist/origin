using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Campaigns;

/// <summary>US-069: an operator prepares, opens and closes seasons. Campaigns are off in all of these tests.</summary>
public sealed class SeasonTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Name = "เทศกาลตัวอย่าง";
    private const string Text = "ข้อความตัวอย่างสำหรับเทศกาลนี้";

    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = new AdminApi(Database.App);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-069-AC01 and AC05, without brands.</summary>
    [Fact]
    public async Task ASeasonIsPreparedOpenedClosedAndOpenedAgain()
    {
        var firstDay = _api.Day(1);
        var created = await _operator.ExpectAsync(HttpStatusCode.Created, "seasons", Body(1, 14));
        var id = created.GetProperty("id").GetGuid();
        var later = await CreatedAsync(15, 21);
        Assert.Equal(("draft", "upcoming", false, 1), Describe(created));
        Assert.Equal((Name, Text, $"{_api.Day(1):O}", $"{_api.Day(14):O}", $"{_api.Day(1):O}", 5),
            (created.Text("name"), created.Text("text"), created.Text("firstDay"), created.Text("lastDay"),
                created.Text("lastRequestDay"), created.GetProperty("productLimit").GetInt32()));
        Assert.Equal([later, id], (await _operator.GetAsync("seasons")).EnumerateArray().Select(row => row.GetProperty("id").GetGuid()));

        Assert.Equal(("open", "upcoming", true, 2), Describe(await SwitchAsync(id, "open", 1)));
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "season_changed", $"seasons/{id}/close", new { version = 1 });
        Assert.Equal(("closed", "upcoming", false, 3), Describe(await SwitchAsync(id, "close", 2)));
        Assert.Equal(("open", "upcoming", true, 4), Describe(await SwitchAsync(id, "open", 3)));
        _api.Clock.Advance(TimeSpan.FromSeconds(1));
        await _operator.PutAsync($"seasons/{id}", Body(1, 13, version: 4)).ExpectAsync(HttpStatusCode.OK);
        _api.Clock.Advance(TimeSpan.FromDays(2));
        // The session of the operator has ended by then.
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        Assert.Equal(("open", "running", false, 5), Describe(await _operator.GetAsync($"seasons/{id}")));

        string[] records =
        [
            $"season.created draft {created.Text("lastDay")} 5", $"season.opened draft>open {created.Text("lastDay")} 5",
            $"season.closed open>closed {created.Text("lastDay")} 5", $"season.opened closed>open {created.Text("lastDay")} 5",
            $"season.changed open>open {firstDay.AddDays(12):O} 5"
        ];
        Assert.Equal(records, await QueryAsync($"""
            SELECT concat_ws(' ', action, concat_ws('>', changes->'status'->>'from', changes->'status'->>'to'),
                changes->'lastDay'->>'to', changes->'productLimit'->>'to')
            FROM audit.records WHERE target_type = 'season' AND target_id = '{id}' AND actor_type = 'operator'
            ORDER BY occurred_at
            """));
        Assert.DoesNotContain("ตัวอย่าง", string.Join('\n', await QueryAsync(
            "SELECT changes::text FROM audit.records WHERE target_type = 'season'")), StringComparison.Ordinal);
    }

    /// <summary>US-069-AC02.</summary>
    [Fact]
    public async Task ASeasonThatBreaksARuleIsNotSaved()
    {
        var refused = await _operator.ExpectAsync(HttpStatusCode.BadRequest, "seasons", Body(1, 6));
        Assert.Equal(["lastDay season_days_invalid"], refused.Fields());
        Assert.Empty((await _operator.GetAsync("seasons")).EnumerateArray());
    }

    /// <summary>US-069-AC03.</summary>
    [Fact]
    public async Task NoTwoSeasonsShareADay()
    {
        var first = await CreatedAsync(1, 10);
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "season_overlap", "seasons", Body(10, 20));
        var second = await CreatedAsync(11, 20);
        await _operator.PutAsync($"seasons/{first}", Body(1, 11, version: 1)).ExpectAsync(HttpStatusCode.Conflict, "season_overlap");
        Assert.Equal(1, (await _operator.GetAsync($"seasons/{first}")).GetProperty("version").GetInt32());

        await _operator.DeleteAsync($"seasons/{second}?version=1").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.PutAsync($"seasons/{first}", Body(1, 11, version: 1)).ExpectAsync(HttpStatusCode.OK);
    }

    /// <summary>US-069-AC03: both saved and both moved at the same moment.</summary>
    [Fact]
    public async Task OfTwoSeasonsAtTheSameMomentOnlyOneGetsTheDays()
    {
        var colleague = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        for (var round = 0; round < 5; round++)
        {
            var free = 100 + (round * 40);
            await OnlyOneAsync(HttpStatusCode.Created,
                _operator.PostAsync("seasons", Body(free, free + 9)), colleague.PostAsync("seasons", Body(free + 9, free + 18)));

            var (one, two) = (await CreatedAsync(1, 7), await CreatedAsync(8, 14));
            await OnlyOneAsync(HttpStatusCode.OK,
                _operator.PutAsync($"seasons/{one}", Body(free + 20, free + 29, version: 1)),
                colleague.PutAsync($"seasons/{two}", Body(free + 29, free + 38, version: 1)));
            await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM campaigns.seasons");
        }

        static async Task OnlyOneAsync(HttpStatusCode success, params Task<HttpResponseMessage>[] sending)
        {
            var answers = await Task.WhenAll(sending);
            Assert.Single(answers, row => row.StatusCode == success);
            var refused = await answers.Single(row => row.StatusCode != success).ExpectAsync(HttpStatusCode.Conflict);
            Assert.Equal("season_overlap", refused.Text("code"));
        }
    }

    [Fact]
    public async Task ASeasonThatWasOpenedCannotBeDeleted()
    {
        var id = await CreatedAsync(1, 7);
        await SwitchAsync(id, "open", 1);
        await _operator.DeleteAsync($"seasons/{id}?version=2").ExpectAsync(HttpStatusCode.Conflict, "season_state_invalid");
        await _operator.DeleteAsync($"seasons/{Guid.NewGuid()}?version=1").ExpectAsync(HttpStatusCode.NotFound, "season_unknown");
    }

    /// <summary>US-069-AC07. ApiAccessTests covers callers without a session.</summary>
    [Fact]
    public async Task WithoutThePermissionSeasonsAreRefused()
    {
        var id = await CreatedAsync(1, 7);
        await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM identity.user_roles");

        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync("seasons"));
        Assert.Equal(HttpStatusCode.Forbidden, await _operator.StatusAsync($"seasons/{id}"));
        await _operator.PostAsync("seasons", Body(8, 14)).ExpectAsync(HttpStatusCode.Forbidden);
        await _operator.PutAsync($"seasons/{id}", Body(1, 8, version: 1)).ExpectAsync(HttpStatusCode.Forbidden);
        await _operator.PostAsync($"seasons/{id}/open", new { version = 1 }).ExpectAsync(HttpStatusCode.Forbidden);
        await _operator.PostAsync($"seasons/{id}/close", new { version = 1 }).ExpectAsync(HttpStatusCode.Forbidden);
        await _operator.DeleteAsync($"seasons/{id}?version=1").ExpectAsync(HttpStatusCode.Forbidden);
    }

    /// <summary>A season on these days, counted from today, that takes requests until its first day.</summary>
    private Dictionary<string, object> Body(int firstDay, int lastDay, int? version = null)
    {
        var body = new Dictionary<string, object>
        {
            ["name"] = Name, ["text"] = Text, ["firstDay"] = _api.Day(firstDay), ["lastDay"] = _api.Day(lastDay),
            ["lastRequestDay"] = _api.Day(firstDay), ["productLimit"] = 5
        };
        if (version is { } seen)
            body["version"] = seen;
        return body;
    }

    private async Task<Guid> CreatedAsync(int firstDay, int lastDay) =>
        (await _operator.ExpectAsync(HttpStatusCode.Created, "seasons", Body(firstDay, lastDay))).GetProperty("id").GetGuid();

    /// <summary>The clock moves on first, so that the audit records have an order.</summary>
    private Task<JsonElement> SwitchAsync(Guid id, string action, int version)
    {
        _api.Clock.Advance(TimeSpan.FromSeconds(1));
        return _operator.ExpectAsync(HttpStatusCode.OK, $"seasons/{id}/{action}", new { version });
    }

    private static (string?, string?, bool, int) Describe(JsonElement season) => (season.Text("status"), season.Text("phase"),
        season.GetProperty("takesRequests").GetBoolean(), season.GetProperty("version").GetInt32());

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
