using System.Globalization;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.UnitTests.Campaigns;

/// <summary>US-069: what an operator can save, and which change each state allows. A day in Bangkok starts at 17:00 UTC.</summary>
public sealed class SeasonTests
{
    private static readonly DateTimeOffset Now = At("2027-01-10T03:00:00Z");

    /// <summary>11 to 24 January, with requests until 15 January.</summary>
    private static readonly SeasonContent Content = new(
        "เทศกาลตัวอย่าง", new string('ช', SeasonContent.MinText), new(2027, 1, 11), new(2027, 1, 24), new(2027, 1, 15), 10);

    /// <summary>US-069-AC02. 365 days after 10 January 2027 is 10 January 2028.</summary>
    [Theory]
    [InlineData("2027-01-11", "2027-01-17", "2027-01-10", "2027-01-10T16:59:59Z", null)]
    [InlineData("2027-01-11", "2027-02-10", "2027-02-10", "2027-01-10T03:00:00Z", null)]
    [InlineData("2028-01-10", "2028-01-16", "2027-01-10", "2027-01-10T03:00:00Z", null)]
    [InlineData("2027-01-11", "2027-01-17", "2027-01-11", "2027-01-10T17:00:00Z", "season_days_invalid firstDay")]
    [InlineData("2028-01-11", "2028-01-17", "2027-01-10", "2027-01-10T03:00:00Z", "season_days_invalid firstDay")]
    [InlineData("2027-01-11", "2027-01-16", "2027-01-10", "2027-01-10T03:00:00Z", "season_days_invalid lastDay")]
    [InlineData("2027-01-11", "2027-02-11", "2027-01-10", "2027-01-10T03:00:00Z", "season_days_invalid lastDay")]
    [InlineData("2027-01-11", "2027-01-17", "2027-01-09", "2027-01-10T03:00:00Z", "season_request_day_invalid lastRequestDay")]
    [InlineData("2027-01-11", "2027-01-17", "2027-01-18", "2027-01-10T03:00:00Z", "season_request_day_invalid lastRequestDay")]
    public void TheDaysMustFitTheCalendar(string first, string last, string lastRequest, string now, string? refusal)
    {
        var content = Content with { FirstDay = Day(first), LastDay = Day(last), LastRequestDay = Day(lastRequest) };

        Assert.Equal(refusal is null ? [] : [refusal], Describe(Season.Create(content, At(now)).Errors));
    }

    /// <summary>US-069-AC02.</summary>
    [Fact]
    public void EveryFieldIsNeededAndHasLimits()
    {
        Assert.Equal(
            ["season_name_invalid name", "season_text_invalid text", "season_days_invalid firstDay", "season_days_invalid lastDay",
                "season_request_day_invalid lastRequestDay", "season_limit_invalid productLimit"],
            Refusals(new SeasonContent(null, null, null, null, null, null)));

        foreach (var name in (string[])[" ช ", new('ช', 41), "ชื่อ\nสองบรรทัด"])
            Assert.Equal(["season_name_invalid name"], Refusals(Content with { Name = name }));
        foreach (var text in (string[])[new('ช', 19), new('ช', 201)])
            Assert.Equal(["season_text_invalid text"], Refusals(Content with { Text = text }));
        foreach (var limit in (int[])[0, 11])
            Assert.Equal(["season_limit_invalid productLimit"], Refusals(Content with { ProductLimit = limit }));

        Assert.Empty(Refusals(Content with { Name = new('ช', 40), Text = new('ช', 200), ProductLimit = 1 }));
        Assert.Empty(Refusals(Content with { Name = " ชา " }));
    }

    /// <summary>A day that stays is not compared with today again.</summary>
    [Fact]
    public void ARunningSeasonCanBeCorrectedUntilItIsOver()
    {
        var season = Opened();
        var running = At("2027-01-20T03:00:00Z");

        Assert.Empty(Describe(season.Change(season.Version, Content with { Name = "ชื่อใหม่" }, 0, running).Errors));
        Assert.Equal(("ชื่อใหม่", 3), (season.Name, season.Version));
        Assert.Equal(["season_request_day_invalid lastRequestDay"], Describe(
            season.Change(season.Version, Content with { LastRequestDay = new(2027, 1, 19) }, 0, running).Errors));
        Assert.Equal(["season_days_invalid firstDay"], Describe(
            season.Change(season.Version, Content with { FirstDay = new(2027, 1, 12) }, 0, running).Errors));
        // It can end earlier, but not on a day that is over.
        Assert.Equal(["season_days_invalid lastDay"], Describe(
            season.Change(season.Version, Content with { LastDay = new(2027, 1, 19) }, 0, running).Errors));
        Assert.True(season.Change(season.Version, Content with { LastDay = new(2027, 1, 20) }, 0, running).IsSuccess);
        Assert.True(season.Change(season.Version, Content, 0, running).IsSuccess);

        Assert.Equal(["season_state_invalid "], Describe(season.Change(season.Version, Content, 0, At("2027-01-24T17:00:00Z")).Errors));
    }

    /// <summary>US-069-AC04.</summary>
    [Fact]
    public void TheFirstApprovalFixesTheDaysAndTheNumberCannotGoBelowThoseApproved()
    {
        var season = Opened();
        season.Admit(Now);
        Assert.Equal(2, season.Version);

        foreach (var moved in (SeasonContent[])
                 [Content with { FirstDay = new(2027, 1, 12) }, Content with { LastDay = new(2027, 1, 25) }])
            Assert.Equal(["season_days_fixed "], Describe(season.Change(2, moved, 3, Now).Errors));
        Assert.Equal(["season_limit_too_low "], Describe(season.Change(2, Content with { ProductLimit = 2 }, 3, Now).Errors));

        var allowed = Content with { Name = "ชื่อใหม่", LastRequestDay = new(2027, 1, 20), ProductLimit = 3 };
        Assert.True(season.Change(2, allowed, 3, Now).IsSuccess);
    }

    /// <summary>US-069-AC05. The last day for requests ends at 17:00 UTC.</summary>
    [Fact]
    public void RequestsAreTakenWhileOpenUntilTheirLastDayEnds()
    {
        var lastMoment = At("2027-01-15T16:59:59Z");
        var tooLate = At("2027-01-15T17:00:00Z");
        var season = Created();
        Assert.False(season.TakesRequests(Now));
        Assert.Equal(["season_state_invalid "], Describe(season.Close(1, Now).Errors));
        Assert.Equal(["season_state_invalid "], Describe(season.Open(1, tooLate).Errors));

        Assert.True(season.Open(1, lastMoment).IsSuccess);
        Assert.Equal((true, false), (season.TakesRequests(lastMoment), season.TakesRequests(tooLate)));
        Assert.Equal(["season_state_invalid "], Describe(season.Open(2, Now).Errors));

        Assert.True(season.Close(2, Now).IsSuccess);
        Assert.False(season.TakesRequests(Now));
        Assert.Equal(["season_state_invalid "], Describe(season.Open(3, tooLate).Errors));
        Assert.True(season.Open(3, lastMoment).IsSuccess);
        Assert.Equal(["season_state_invalid "], Describe(season.Close(4, At("2027-01-24T17:00:00Z")).Errors));
    }

    [Fact]
    public void OnlyASeasonThatWasNeverOpenedCanBeDeleted()
    {
        Assert.Null(Created().CheckDelete(1));
        Assert.Equal("season_changed", Created().CheckDelete(2)?.Code);
        var season = Opened();
        Assert.True(season.Close(2, Now).IsSuccess);
        Assert.Equal("season_state_invalid", season.CheckDelete(3)?.Code);
    }

    private static Season Created()
    {
        Assert.True(Season.Create(Content, Now).TryGetValue(out var season));
        return season;
    }

    private static Season Opened()
    {
        var season = Created();
        Assert.True(season.Open(1, Now).IsSuccess);
        return season;
    }

    private static IEnumerable<string> Refusals(SeasonContent content) => Describe(Season.Create(content, Now).Errors);

    private static IEnumerable<string> Describe(IEnumerable<Error> errors) =>
        errors.Select(error => $"{error.Code} {error.Field}");

    private static DateOnly Day(string value) => DateOnly.Parse(value, CultureInfo.InvariantCulture);

    private static DateTimeOffset At(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}
