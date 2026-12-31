using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-055: 90 full days in Bangkok, and a warning 14 days before the limit.</summary>
public sealed class BrandInactivityTests
{
    private static readonly DateOnly LastDay = new(2026, 1, 1);
    private static readonly BrandInactivity Inactivity = new();

    /// <summary>1 April is the 90th day after 1 January. A day in Bangkok starts at 17:00 UTC.</summary>
    [Theory]
    [InlineData("2026-01-01T03:00:00Z", false)]
    [InlineData("2026-04-01T16:59:59Z", false)]
    [InlineData("2026-04-01T17:00:00Z", true)]
    public void ABrandIsInactiveAfterNinetyFullDays(string now, bool isInactive)
    {
        Assert.Equal(isInactive, Inactivity.IsInactive(LastDay, At(now)));
        Assert.False(Inactivity.IsInactive(null, At(now)));
    }

    [Fact]
    public void TheOwnerIsWarnedOnDaySeventySixAndToldOnTheFirstHiddenDay()
    {
        Assert.Equal(At("2026-03-17T17:00:00Z"), Inactivity.WarnsAt(LastDay));
        Assert.Equal(At("2026-04-01T17:00:00Z"), Inactivity.HidesAt(LastDay));
    }

    [Theory]
    [InlineData(90, 14, true)]
    [InlineData(14, 14, false)]
    [InlineData(90, 0, false)]
    public void TheWarningComesBeforeTheLimit(int hideAfterDays, int warnDaysBefore, bool isValid) =>
        Assert.Equal(isValid, new BrandInactivity { HideAfterDays = hideAfterDays, WarnDaysBefore = warnDaysBefore }.IsValid);

    private static DateTimeOffset At(string value) =>
        DateTimeOffset.Parse(value, System.Globalization.CultureInfo.InvariantCulture);
}
