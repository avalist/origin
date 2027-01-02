using System.Globalization;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Campaigns.Domain;

namespace Origin.Modules.UnitTests.Campaigns;

/// <summary>US-064 and US-066 to US-068: what an owner can ask for, when it can be sent, taken back, cancelled or stopped, and who is shown. A day in Bangkok starts at 17:00 UTC.</summary>
public sealed class CampaignTests
{
    private const string Launch = "product_launch";
    private const string Featured = "featured_product";
    private const string Spotlight = "brand_spotlight";
    private const string Seasonal = "seasonal_collection";

    private static readonly CampaignSettings Settings = new();
    private static readonly DateTimeOffset Now = At("2027-01-10T03:00:00Z");
    private static readonly DateOnly Tomorrow = new(2027, 1, 11);
    private static readonly string Story = new('ช', CampaignContent.MinText);

    /// <summary>US-064-AC03. 60 days after 10 January is 11 March.</summary>
    [Theory]
    [InlineData(Featured, "2027-01-11", 7, "2027-01-10T16:59:59Z", null)]
    [InlineData(Featured, "2027-01-11", 7, "2027-01-10T17:00:00Z", "campaign_days_invalid firstDay")]
    [InlineData(Featured, "2027-02-26", 14, "2027-01-10T03:00:00Z", null)]
    [InlineData(Featured, "2027-02-27", 14, "2027-01-10T03:00:00Z", "campaign_days_invalid firstDay")]
    [InlineData(Featured, "9999-12-31", 14, "2027-01-10T03:00:00Z", "campaign_days_invalid firstDay")]
    [InlineData(Featured, "2027-01-11", 10, "2027-01-10T03:00:00Z", "campaign_period_invalid days")]
    [InlineData(Launch, "2027-01-11", 14, "2027-01-10T03:00:00Z", "campaign_period_invalid days")]
    public void TheDaysMustFitTheTypeAndTheCalendar(string type, string firstDay, int days, string now, string? refusal)
    {
        var content = new CampaignContent([], null, null, DateOnly.Parse(firstDay, CultureInfo.InvariantCulture), days);

        var created = Campaign.Create(Guid.NewGuid(), type, null, content, Settings, At(now));

        Assert.Equal(refusal is null ? [] : [refusal], Describe(created.Errors));
    }

    [Fact]
    public void ALaunchAlwaysTakesSevenDays()
    {
        var campaign = Create(Launch, Empty with { FirstDay = Tomorrow });

        Assert.Equal((7, new DateOnly(2027, 1, 17)), (campaign.Days, campaign.LastDay));
    }

    [Fact]
    public void ContentThatTheTypeDoesNotHaveIsRefused()
    {
        var product = Guid.NewGuid();
        Assert.Equal(["campaign_products_invalid productIds", "campaign_image_invalid imageId", "campaign_text_invalid text"],
            Refusals(Featured, Empty with { ProductIds = [product, Guid.NewGuid()], ImageId = Guid.NewGuid(), Text = Story }));
        Assert.Equal(["campaign_products_invalid productIds", "campaign_text_invalid text"],
            Refusals(Spotlight, Empty with { ProductIds = [product, product], Text = $"{Story}\n{Story}" }));
        Assert.Equal(["campaign_text_invalid text"],
            Refusals(Spotlight, Empty with { Text = new string('ช', CampaignContent.MaxText + 1) }));
        Assert.Equal(["campaign_type_invalid type"], Refusals("unknown", Empty));
    }

    [Fact]
    public void AnUnfinishedRequestCanBeSavedButNotSent()
    {
        var campaign = Create(Spotlight, Empty with { Text = Story[1..] });

        Assert.Equal(
            [
                "campaign_incomplete ", "campaign_products_invalid productIds", "campaign_image_invalid imageId",
                "campaign_text_invalid text", "campaign_days_invalid firstDay", "campaign_period_invalid days"
            ],
            Describe(campaign.CheckSend(1, null, Settings, Now).Errors));

        var complete = new CampaignContent([Guid.NewGuid()], Story, Guid.NewGuid(), Tomorrow, 14);
        Assert.True(campaign.Change(1, complete, Settings, Now).IsSuccess);
        Assert.Equal(["campaign_changed "], Describe(campaign.CheckSend(1, null, Settings, Now).Errors));
        Assert.True(campaign.CheckSend(2, null, Settings, Now).IsSuccess);
        // The first day comes while it waits in the drafts.
        Assert.Equal(["campaign_days_invalid firstDay"], Describe(campaign.CheckSend(2, null, Settings, Now.AddDays(1)).Errors));
    }

    /// <summary>US-064-AC05. A waiting request counts even after its first day has come.</summary>
    [Fact]
    public void ASentRequestCountsAndCannotBeChangedOrDeleted()
    {
        var content = Empty with { ProductIds = [Guid.NewGuid()], FirstDay = Tomorrow, Days = 7 };
        var campaign = Create(Featured, content);
        Assert.False(campaign.IsOpen(Now));
        Assert.Null(campaign.CheckDelete(1));

        campaign.Send(null, Now);

        Assert.True(campaign.IsOpen(Now.AddDays(30)));
        Assert.Equal(["campaign_state_invalid "], Describe(campaign.Change(2, content, Settings, Now).Errors));
        Assert.Equal(["campaign_state_invalid "], Describe(campaign.CheckSend(2, null, Settings, Now).Errors));
        Assert.Equal("campaign_state_invalid", campaign.CheckDelete(2)?.Code);
    }

    /// <summary>US-070-AC03 and AC04. The season takes requests until 15 January and lasts from 11 to 24 January.</summary>
    [Fact]
    public void ARequestForASeasonFollowsItsDaysUntilItIsApproved()
    {
        var (lastRequest, tooLate, over) = (At("2027-01-15T16:59:59Z"), At("2027-01-15T17:00:00Z"), At("2027-01-24T17:00:00Z"));
        var season = Season();
        Assert.Equal(["campaign_season_invalid seasonId"], Join(season, Empty, Now));
        Assert.True(season.Open(1, Now).IsSuccess);
        Assert.Equal(["campaign_season_invalid seasonId"], Join(null, Empty, Now));
        Assert.Equal(["campaign_season_invalid seasonId"],
            Describe(Campaign.Create(Guid.NewGuid(), Launch, season, Empty, Settings, Now).Errors));
        Assert.Equal(["campaign_days_invalid firstDay", "campaign_period_invalid days"],
            Join(season, Empty with { FirstDay = Tomorrow, Days = 14 }, Now));
        Assert.Equal(["season_closed "], Join(season, Empty, tooLate));

        var product = Guid.NewGuid();
        Assert.True(Campaign.Create(Guid.NewGuid(), Seasonal, season, Empty with { ProductIds = [product] }, Settings, lastRequest)
            .TryGetValue(out var campaign));
        Assert.Equal(["season_closed "], Describe(campaign.CheckSend(1, season, Settings, tooLate).Errors));
        Assert.True(campaign.CheckSend(1, season, Settings, lastRequest).IsSuccess);
        campaign.Send(null, lastRequest);
        Assert.Equal((null, new CampaignDays(new(2027, 1, 11), 14, new(2027, 1, 24))), (campaign.FirstDay, campaign.DaysIn(season)));

        // One that was sent before can be sent again until the season ends.
        Assert.True(campaign.TakeBack(2, tooLate).IsSuccess);
        Assert.True(campaign.CheckSend(3, season, Settings, over.AddSeconds(-1)).IsSuccess);
        Assert.Equal(["season_closed "], Describe(campaign.CheckSend(3, season, Settings, over).Errors));

        campaign.Send(null, Now);
        campaign.Approve([new ApprovedProduct(product, Guid.NewGuid(), "tea", "bright")], season, Guid.NewGuid(), Now);
        Assert.Equal((new DateOnly(2027, 1, 11), new DateOnly(2027, 1, 24)), (campaign.FirstDay, campaign.LastDay));
        Assert.True(campaign.TakeBack(5, Now).IsSuccess);
        Assert.Null(campaign.FirstDay);

        static IEnumerable<string> Join(Season? season, CampaignContent content, DateTimeOffset now) =>
            Describe(Campaign.Create(Guid.NewGuid(), Seasonal, season, content, Settings, now).Errors);
    }

    /// <summary>US-066-AC02 to AC04. It runs from 11 to 17 January.</summary>
    [Theory]
    [InlineData("approved", "2027-01-10T16:59:59Z", "upcoming", true, true)]
    [InlineData("approved", "2027-01-10T17:00:00Z", "running", false, true)]
    [InlineData("approved", "2027-01-17T16:59:59Z", "running", false, true)]
    [InlineData("approved", "2027-01-17T17:00:00Z", "ended", false, false)]
    [InlineData("submitted", "2027-01-20T03:00:00Z", null, true, true)]
    [InlineData("returned", "2027-01-10T03:00:00Z", null, false, true)]
    [InlineData("refused", "2027-01-10T03:00:00Z", null, false, false)]
    [InlineData("draft", "2027-01-10T03:00:00Z", null, false, false)]
    public void TheStateAndTheDayDecideWhatTheOwnerCanDo(
        string status, string now, string? phase, bool canTakeBack, bool canCancel)
    {
        Assert.Equal(phase, In(status).PhaseOn(CampaignSettings.DayOf(At(now))));
        Assert.Equal(phase == "running", In(status).IsRunningOn(CampaignSettings.DayOf(At(now))));

        var (takenBack, cancelled) = (In(status), In(status));
        var (wasTakenBack, wasCancelled) =
            (takenBack.TakeBack(takenBack.Version, At(now)), cancelled.Cancel(cancelled.Version, At(now)));

        Assert.Equal(canTakeBack ? [] : ["campaign_state_invalid "], Describe(wasTakenBack.Errors));
        Assert.Equal(canCancel ? [] : ["campaign_state_invalid "], Describe(wasCancelled.Errors));
        Assert.Equal((canTakeBack ? "taken_back" : status, canCancel ? "cancelled" : status), (takenBack.Status, cancelled.Status));
        Assert.Equal(canTakeBack, takenBack.Products[0].RevisionId is null && takenBack.Status == "taken_back");
        // What was approved stays on record.
        Assert.Equal(status == "approved", cancelled.Products[0].RevisionId is not null);
    }

    /// <summary>US-068-AC03 and AC06. It runs from 11 to 17 January.</summary>
    [Theory]
    [InlineData("submitted", "2027-01-10T03:00:00Z", "approved returned refused")]
    [InlineData("approved", "2027-01-10T16:59:59Z", "approved stopped")]
    [InlineData("approved", "2027-01-17T16:59:59Z", "approved stopped")]
    [InlineData("approved", "2027-01-17T17:00:00Z", "")]
    [InlineData("returned", "2027-01-10T03:00:00Z", "")]
    [InlineData("stopped", "2027-01-12T03:00:00Z", "")]
    public void TheStateAndTheDayDecideWhatAnOperatorCanDo(string status, string now, string allowed)
    {
        var campaign = In(status);

        Assert.Equal(allowed, string.Join(' ', ((string[])["approved", "returned", "refused", "stopped"])
            .Where(decision => campaign.CheckDecide(campaign.Version, decision, At(now)) is null)));
        Assert.Equal("campaign_changed", campaign.CheckDecide(campaign.Version - 1, "approved", At(now))?.Code);
    }

    [Fact]
    public void AStoppedCampaignIsOverButKeepsWhatWasApproved()
    {
        var campaign = In("stopped");

        Assert.False(campaign.IsOpen(Now));
        Assert.Equal(Now, campaign.EndedAt);
        Assert.NotNull(campaign.Products[0].RevisionId);
        Assert.Equal(["campaign_state_invalid "], Describe(campaign.TakeBack(campaign.Version, Now).Errors));
        Assert.Equal(["campaign_state_invalid "], Describe(campaign.Cancel(campaign.Version, Now).Errors));
    }

    /// <summary>The highest number on any one day, and for launches only those that start on the same day.</summary>
    [Fact]
    public void TheSharingNumberIsTheHighestOfOneDay()
    {
        Booking[] others =
        [
            new(Featured, "bright", Tomorrow, 7, 2), new(Featured, "bright", Tomorrow.AddDays(6), 7, 1),
            new(Featured, "bright", Tomorrow.AddDays(7), 7, 1), new(Featured, "floral", Tomorrow, 14, 5),
            new(Launch, null, Tomorrow, 7, 1), new(Launch, null, Tomorrow.AddDays(1), 7, 4)
        ];

        Assert.Equal(3, SharedDay.Highest(others, new Booking(Featured, "bright", Tomorrow, 14, 1)));
        Assert.Equal(1, SharedDay.Highest(others, new Booking(Launch, null, Tomorrow, 7, 1)));
        Assert.Equal(0, SharedDay.Highest(others, new Booking(Spotlight, null, Tomorrow, 7, 1)));
    }

    /// <summary>US-067-AC02. A campaign that cannot be shown takes no turn from the others.</summary>
    [Fact]
    public void EveryBrandThatCanBeShownHasTheSameChance()
    {
        const int openings = 10_000;
        var (busy, quiet, hidden) = (Of(Guid.NewGuid(), 3), Of(Guid.NewGuid(), 1), Of(Guid.NewGuid(), 2));
        // One campaign of the busy brand is hidden too.
        var unseen = hidden.Append(busy[0]).ToHashSet();
        Campaign[] sharing = [.. busy, .. quiet, .. hidden];
        var random = new Random(1);

        var shown = Enumerable.Range(0, openings)
            .Select(_ => Turns.Order(sharing, random).First(campaign => !unseen.Contains(campaign)))
            .CountBy(campaign => campaign).ToDictionary();

        Assert.Equal(3, shown.Count);
        Assert.InRange(shown[quiet[0]], openings * 0.48, openings * 0.52);
        Assert.InRange(shown[busy[1]], openings * 0.23, openings * 0.27);

        static Campaign[] Of(Guid brand, int count) =>
            [.. Enumerable.Range(0, count).Select(_ =>
            {
                Assert.True(Campaign.Create(brand, Featured, null, Empty, Settings, Now).TryGetValue(out var campaign));
                return campaign;
            })];
    }

    /// <summary>A Featured Product that reached this state before its first day.</summary>
    private static Campaign In(string status)
    {
        var product = Guid.NewGuid();
        var campaign = Create(Featured, Empty with { ProductIds = [product], FirstDay = Tomorrow, Days = 7 });
        if (status == "draft")
            return campaign;
        campaign.Send(null, Now);
        if (status is "approved" or "stopped")
            campaign.Approve([new ApprovedProduct(product, Guid.NewGuid(), "tea", "bright")], null, Guid.NewGuid(), Now);
        if (status is not ("approved" or "submitted"))
            campaign.Decline(status, "Synthetic reason", Guid.NewGuid(), Now);
        return campaign;
    }

    private static Season Season()
    {
        var content = new SeasonContent("เทศกาลตัวอย่าง", Story, Tomorrow, new(2027, 1, 24), new(2027, 1, 15), 10);
        Assert.True(Modules.Campaigns.Domain.Season.Create(content, Now).TryGetValue(out var season));
        return season;
    }

    private static CampaignContent Empty => new([], null, null, null, null);

    private static Campaign Create(string type, CampaignContent content)
    {
        Assert.True(Campaign.Create(Guid.NewGuid(), type, null, content, Settings, Now).TryGetValue(out var campaign));
        return campaign;
    }

    private static IEnumerable<string> Refusals(string type, CampaignContent content) =>
        Describe(Campaign.Create(Guid.NewGuid(), type, null, content, Settings, Now).Errors);

    private static IEnumerable<string> Describe(IEnumerable<Error> errors) =>
        errors.Select(error => $"{error.Code} {error.Field}");

    private static DateTimeOffset At(string value) => DateTimeOffset.Parse(value, CultureInfo.InvariantCulture);
}
