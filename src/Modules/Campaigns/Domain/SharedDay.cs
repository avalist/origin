namespace Origin.Modules.Campaigns.Domain;

/// <summary>How many approved campaigns have the same place on one day.</summary>
/// <param name="Type">A code of <see cref="CampaignType"/>.</param>
/// <param name="Taste">The code of the main taste for a Featured Product, and null for other types.</param>
/// <param name="Day">For a Product Launch the day on which they start.</param>
internal sealed record SharedDay(string Type, string? Taste, DateOnly Day, int Count)
{
    /// <summary>Adds up equal campaigns for each day from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public static IReadOnlyList<SharedDay> AddUp(IEnumerable<Booking> bookings, DateOnly from, DateOnly to) =>
    [
        .. bookings.SelectMany(booking => DaysOf(booking)
                .Where(day => day >= from && day <= to)
                .Select(day => new SharedDay(booking.Type, booking.Taste, day, booking.Count)))
            .GroupBy(row => (row.Type, row.Taste, row.Day))
            .Select(rows => new SharedDay(rows.Key.Type, rows.Key.Taste, rows.Key.Day, rows.Sum(row => row.Count)))
            .OrderBy(row => row.Type, StringComparer.Ordinal).ThenBy(row => row.Taste, StringComparer.Ordinal)
            .ThenBy(row => row.Day)
    ];

    /// <summary>The highest number on any one day of a campaign.</summary>
    public static int Highest(IEnumerable<Booking> others, Booking campaign)
    {
        var days = DaysOf(campaign).ToList();
        return AddUp(others, days[0], days[^1])
            .Where(row => row.Type == campaign.Type && row.Taste == campaign.Taste)
            .Select(row => row.Count).DefaultIfEmpty().Max();
    }

    /// <summary>Launches share their place only with those that start on the same day.</summary>
    private static IEnumerable<DateOnly> DaysOf(Booking booking) =>
        Enumerable.Range(0, booking.Type == CampaignType.ProductLaunch.Code ? 1 : booking.Days).Select(booking.FirstDay.AddDays);
}

/// <summary>Approved campaigns with the same place and days.</summary>
internal sealed record Booking(string Type, string? Taste, DateOnly FirstDay, int Days, int Count);
