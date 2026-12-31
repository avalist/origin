using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

public sealed class ChannelTests
{
    private const string Address = "https://shop.example.com/";
    private const string Reason = "Synthetic reason for the owner";
    private static readonly DateTimeOffset Now = new(2026, 12, 31, 3, 0, 0, TimeSpan.Zero);
    private static readonly Guid Operator = Guid.NewGuid();

    /// <summary>US-014-AC01, AC02 and AC06: the first cause that applies is recorded.</summary>
    [Theory]
    [InlineData(false, false, "live", null)]
    [InlineData(false, true, "review", "duplicate_address")]
    [InlineData(true, true, "review", "open_review")]
    public void AnAddedChannelIsLiveUnlessARuleApplies(bool hasOpenReview, bool isUsedElsewhere, string status, string? cause)
    {
        var channel = Added(new(hasOpenReview, isUsedElsewhere));

        Assert.Equal((status, cause), (channel.Status, channel.ReviewCause));
    }

    /// <summary>US-014-AC03 and AC06.</summary>
    [Fact]
    public void AnotherAddressKeepsAHiddenChannelHiddenAndDropsTheEarlierDecision()
    {
        var channel = Added();
        channel.ChangeAddress("https://second.example.com/", new(false, false), Now);
        Assert.Equal(("live", 2), (channel.Status, channel.Version));
        Assert.True(channel.StartReview(2, Reason, Operator, Now).IsSuccess);
        Assert.True(channel.Refuse(3, Reason, Operator, Now).IsSuccess);

        channel.ChangeAddress("https://third.example.com/", new(false, false), Now);

        Assert.Equal(("review", "open_review"), (channel.Status, channel.ReviewCause));
        Assert.Equal((null, null, null), (channel.ReviewReason, channel.ReviewBy, channel.DecisionReason));
    }

    /// <summary>US-014-AC04 and AC07.</summary>
    [Fact]
    public void OnlyTheVersionThatTheOperatorSawCanBeReviewedAndDecided()
    {
        var channel = Added();
        Assert.Equal("channel_changed", channel.Pass(1, Operator, Now).Errors[0].Code);
        Assert.Equal("channel_changed", channel.StartReview(2, Reason, Operator, Now).Errors[0].Code);
        Assert.True(channel.StartReview(1, $" {Reason} ", Operator, Now).IsSuccess);
        Assert.Equal(("review", "operator", Reason), (channel.Status, channel.ReviewCause, channel.ReviewReason));
        Assert.Equal("channel_not_live", channel.StartReview(2, Reason, Operator, Now).Errors[0].Code);

        Assert.True(channel.Pass(2, Operator, Now).IsSuccess);

        Assert.Equal(("live", 3), (channel.Status, channel.Version));
        Assert.Equal("channel_changed", channel.Refuse(2, Reason, Operator, Now).Errors[0].Code);
    }

    private static Channel Added(ChannelAddressUse? use = null) =>
        Channel.Add(Guid.NewGuid(), "website", Address, use ?? new(false, false), Now);
}
