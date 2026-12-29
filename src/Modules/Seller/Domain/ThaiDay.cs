namespace Origin.Modules.Seller.Domain;

/// <summary>Dates of documents and approvals are whole days in Thailand.</summary>
internal static class ThaiDay
{
    /// <summary>Thailand has had no other offset since 1920, so this needs no time zone data.</summary>
    private static readonly TimeSpan Offset = TimeSpan.FromHours(7);

    public static DateOnly Of(DateTimeOffset time) => DateOnly.FromDateTime(time.ToOffset(Offset).DateTime);

    /// <summary>
    /// The first moment after the day, in UTC. The last day that a date can hold, which people use for "never", has no
    /// day after it and ends with time itself.
    /// </summary>
    public static DateTimeOffset EndOf(DateOnly day) => day == DateOnly.MaxValue
        ? DateTimeOffset.MaxValue
        : new DateTimeOffset(day.AddDays(1).ToDateTime(TimeOnly.MinValue), Offset).ToUniversalTime();
}
