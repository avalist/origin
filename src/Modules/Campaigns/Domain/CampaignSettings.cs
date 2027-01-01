namespace Origin.Modules.Campaigns.Domain;

/// <summary>The limits that can change without a release. All days of a campaign are those of Bangkok.</summary>
internal sealed class CampaignSettings
{
    public const string Section = "Campaigns";

    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    /// <summary>How many days after today the last day of a campaign can be.</summary>
    public int BookingDays { get; set; } = 60;

    /// <summary>How many campaigns of one brand can wait, or be approved and not over.</summary>
    public int OpenLimit { get; set; } = 3;

    /// <summary>The longest campaign must fit when it starts tomorrow.</summary>
    public bool IsValid => BookingDays >= 15 && OpenLimit > 0;

    public static DateOnly DayOf(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(Bangkok).DateTime);

    public static DateOnly EarliestFirstDay(DateTimeOffset now) => DayOf(now).AddDays(1);

    public DateOnly LatestLastDay(DateTimeOffset now) => DayOf(now).AddDays(BookingDays);
}
