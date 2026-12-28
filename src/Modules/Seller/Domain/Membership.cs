namespace Origin.Modules.Seller.Domain;

internal static class BrandRoles
{
    public const string Owner = "owner";
    public const string Staff = "staff";
}

/// <summary>What an owner can let staff do. The owner holds all of them.</summary>
internal static class BrandRights
{
    public static IReadOnlyList<string> All { get; } =
        ["products.manage", "storefront.manage", "complaints.reply", "reports.read", "evidence.access"];
}

/// <summary>An account's place in a brand. Rows are never deleted, so <see cref="EndedAt"/> ends one.</summary>
internal sealed class Membership
{
    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid AccountId { get; init; }
    public required string Role { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
    public Guid? EndedBy { get; init; }
    public int Version { get; init; }
}

internal sealed class MembershipRight
{
    public Guid BrandId { get; init; }
    public Guid MembershipId { get; init; }
    public required string Right { get; init; }
}
