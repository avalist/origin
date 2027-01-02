namespace Origin.Modules.Engagement.Domain;

/// <summary>
/// A short text that a brand wrote for its followers. It is live at once. A deleted one stays in the table, because it
/// counts towards the limit of its day, and nothing shows it again.
/// </summary>
internal sealed class BrandUpdate
{
    public const int TextLength = 500;

    /// <summary>How many new ones a brand can write on one day in Bangkok.</summary>
    public const int DailyLimit = 3;

    private static readonly TimeSpan Bangkok = TimeSpan.FromHours(7);

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>Plain text that can have line breaks.</summary>
    public required string Text { get; set; }

    /// <summary>It was published when the brand chose it, and may not be now.</summary>
    public Guid? ProductId { get; set; }

    public Guid PublishedBy { get; init; }

    /// <summary>It never changes, and decides the place in every list.</summary>
    public DateTimeOffset PublishedAt { get; init; }

    public DateTimeOffset? EditedAt { get; private set; }
    public DateTimeOffset? DeletedAt { get; private set; }
    public int Version { get; private set; } = 1;

    public static bool IsText(string? text) =>
        text?.Trim().Length is >= 1 and <= TextLength && !text.Contains('\0', StringComparison.Ordinal);

    /// <summary>When the day in Bangkok began.</summary>
    public static DateTimeOffset StartOfDay(DateTimeOffset now) =>
        new DateTimeOffset(now.ToOffset(Bangkok).Date, Bangkok).ToUniversalTime();

    /// <summary>Returns false, without marking it as edited, if nothing is different.</summary>
    public bool Edit(string text, Guid? productId, DateTimeOffset now)
    {
        if (Text == text.Trim() && ProductId == productId)
            return false;
        (Text, ProductId, EditedAt) = (text.Trim(), productId, now);
        Version++;
        return true;
    }

    public void Delete(DateTimeOffset now)
    {
        DeletedAt = now;
        Version++;
    }
}
