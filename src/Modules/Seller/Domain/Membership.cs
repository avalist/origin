namespace Origin.Modules.Seller.Domain;

internal static class BrandRoles
{
    public const string Owner = "owner";
    public const string Staff = "staff";
}

/// <summary>An account's place in a brand. Rows are never deleted, so <see cref="EndedAt"/> ends one.</summary>
internal sealed class Membership
{
    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid AccountId { get; init; }
    public required string Role { get; init; }
    public DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; private set; }
    public Guid? EndedBy { get; private set; }
    public int Version { get; private set; } = 1;

    /// <summary>The rights are rows of their own. The new version makes a change based on the old ones fail.</summary>
    public void RightsChanged() => Version++;

    public void End(Guid endedBy, DateTimeOffset now)
    {
        EndedAt = now;
        EndedBy = endedBy;
        Version++;
    }
}

internal sealed class MembershipRight
{
    public Guid BrandId { get; init; }
    public Guid MembershipId { get; init; }
    public required string Right { get; init; }
}
