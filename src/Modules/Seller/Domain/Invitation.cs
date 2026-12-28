namespace Origin.Modules.Seller.Domain;

internal static class InvitationStatus
{
    public const string Pending = "pending";
    public const string Accepted = "accepted";
    public const string Revoked = "revoked";
}

/// <summary>One address, one brand and one role. Expiry is worked out from the time and never stored as a status.</summary>
internal sealed class Invitation
{
    public const int EmailLength = 256;
    public const int ReasonLength = 300;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public required string Role { get; init; }
    public required string Email { get; init; }
    public required string NormalizedEmail { get; init; }
    public required string[] Rights { get; init; }

    /// <summary>Starts at one. Each resend raises it and replaces the link.</summary>
    public int IssueNumber { get; init; }

    public required byte[] TokenHash { get; init; }

    /// <summary>Null once the invitation has ended.</summary>
    public string? EncryptedToken { get; init; }

    public DateTimeOffset ExpiresAt { get; init; }
    public required string Status { get; init; }
    public Guid InvitedBy { get; init; }

    /// <summary>Why the owner is being changed.</summary>
    public string? Reason { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EndedAt { get; init; }
}

/// <summary>One row per issue, for the daily limit.</summary>
internal sealed class InvitationSend
{
    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid InvitationId { get; init; }
    public int IssueNumber { get; init; }
    public DateTimeOffset SentAt { get; init; }
}
