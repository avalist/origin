namespace Origin.Modules.Reporting.Domain;

/// <summary>What is counted. The codes are stored, so never change them.</summary>
internal static class FactType
{
    public const string View = "view";
    public const string OutboundClick = "outbound_click";
    public const string FavoriteAdded = "favorite_added";
    public const string FollowAdded = "follow_added";
}

/// <summary>Which total a fact belongs to.</summary>
/// <param name="BrandId">The brand.</param>
/// <param name="Day">The day in Bangkok.</param>
/// <param name="ProductId">All zeros if the fact concerns the brand and no product.</param>
/// <param name="Type">One of <see cref="FactType"/>.</param>
/// <param name="SignedIn">Whether a consumer did it, and not a guest.</param>
internal readonly record struct CountKey(Guid BrandId, DateOnly Day, Guid ProductId, string Type, bool SignedIn);

/// <summary>A saved total. It never says who was counted.</summary>
internal sealed class DailyCount
{
    public Guid BrandId { get; init; }
    public DateOnly Day { get; init; }

    /// <summary>All zeros if the facts concern the brand and no product, because a primary key cannot hold null.</summary>
    public Guid ProductId { get; init; }

    public string Type { get; init; } = null!;
    public bool SignedIn { get; init; }
    public long Count { get; init; }
}
