namespace Origin.Modules.Seller.Domain;

/// <summary>
/// When a brand counts as inactive, by the last day on which someone from the brand used the portal. Days are those of
/// Bangkok. The answer follows from the date alone and never waits for a job.
/// </summary>
internal sealed class BrandInactivity
{
    public const string Section = "BrandInactivity";

    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    /// <summary>Full days without activity before the products are hidden.</summary>
    public int HideAfterDays { get; set; } = 90;

    /// <summary>How long before the limit the owner is warned.</summary>
    public int WarnDaysBefore { get; set; } = 14;

    public bool IsValid => WarnDaysBefore > 0 && WarnDaysBefore < HideAfterDays;

    public static DateOnly DayOf(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(Bangkok).DateTime);

    /// <summary>A brand whose last active day is before this one is inactive.</summary>
    public DateOnly OldestActiveDay(DateTimeOffset now) => DayOf(now).AddDays(-HideAfterDays);

    /// <summary>A brand that nobody has used yet is not inactive.</summary>
    public bool IsInactive(DateOnly? lastActiveOn, DateTimeOffset now) => lastActiveOn < OldestActiveDay(now);

    /// <summary>The start of the day on which the owner is warned.</summary>
    public DateTimeOffset WarnsAt(DateOnly lastActiveOn) => StartOf(lastActiveOn.AddDays(HideAfterDays - WarnDaysBefore));

    /// <summary>The start of the first inactive day.</summary>
    public DateTimeOffset HidesAt(DateOnly lastActiveOn) => StartOf(lastActiveOn.AddDays(HideAfterDays + 1));

    private static DateTimeOffset StartOf(DateOnly day) =>
        new DateTimeOffset(day.ToDateTime(TimeOnly.MinValue), Bangkok).ToUniversalTime();
}
