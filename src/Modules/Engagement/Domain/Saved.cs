namespace Origin.Modules.Engagement.Domain;

/// <summary>A product that a consumer saved. Only that consumer may ever learn of it.</summary>
internal sealed class Favorite
{
    /// <summary>The most that one account can have.</summary>
    public const int Limit = 500;

    public Guid ConsumerId { get; init; }
    public Guid ProductId { get; init; }
    public Guid BrandId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}

/// <summary>A brand that a consumer follows. Only that consumer may ever learn of it.</summary>
internal sealed class Follow
{
    /// <summary>The most that one account can have.</summary>
    public const int Limit = 200;

    public Guid ConsumerId { get; init; }
    public Guid BrandId { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
}
