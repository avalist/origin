namespace Origin.Modules.Reporting.Domain;

/// <summary>A month of pairs, which is a calendar month in Bangkok and named by its first day.</summary>
internal sealed class EngagementMonth
{
    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    public DateOnly Month { get; init; }

    /// <summary>Null while its pairs still exist. A closed month never changes.</summary>
    public DateTimeOffset? ClosedAt { get; init; }

    public static DateOnly DayOf(DateTimeOffset now) => DateOnly.FromDateTime(now.ToOffset(Bangkok).DateTime);

    public static DateOnly MonthOf(DateOnly day) => new(day.Year, day.Month, 1);

    /// <summary>When 30 full days have passed since the month ended.</summary>
    public static DateTimeOffset ClosesAt(DateOnly month) =>
        new DateTimeOffset(month.AddMonths(1).AddDays(30).ToDateTime(TimeOnly.MinValue), Bangkok).ToUniversalTime();
}

/// <summary>
/// A consumer engaged with a brand in a month. This is the only place that says who, and it is deleted when the month
/// closes.
/// </summary>
internal sealed class EngagementPair
{
    public DateOnly Month { get; init; }
    public Guid BrandId { get; init; }
    public Guid AccountId { get; init; }
}

/// <summary>What is left of a brand's pairs after the month closed.</summary>
internal sealed class FinalMonth
{
    public DateOnly Month { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>How many consumers engaged with the brand.</summary>
    public int Pairs { get; init; }
}
