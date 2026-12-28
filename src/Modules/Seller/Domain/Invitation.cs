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
    public int IssueNumber { get; private set; }

    public required byte[] TokenHash { get; set; }

    /// <summary>Null once the invitation has ended.</summary>
    public string? EncryptedToken { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }
    public required string Status { get; set; }
    public Guid InvitedBy { get; init; }

    /// <summary>Why the owner is being changed.</summary>
    public string? Reason { get; init; }

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? EndedAt { get; private set; }

    public const int DaysValid = 7;

    /// <summary>The same as Identity's normalization of account addresses.</summary>
    public static string Normalize(string email) => email.Normalize().ToUpperInvariant();

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    /// <summary>Gives the invitation a new link, restarts its days and stops the old link.</summary>
    public void Issue(byte[] tokenHash, string encryptedToken, DateTimeOffset now)
    {
        IssueNumber++;
        TokenHash = tokenHash;
        EncryptedToken = encryptedToken;
        ExpiresAt = now.AddDays(DaysValid);
    }

    /// <summary>Stops the link and deletes the copy that could be sent again.</summary>
    public void Revoke(DateTimeOffset now) => End(InvitationStatus.Revoked, now);

    /// <summary>Uses the link up.</summary>
    public void Accept(DateTimeOffset now) => End(InvitationStatus.Accepted, now);

    private void End(string status, DateTimeOffset now)
    {
        Status = status;
        EncryptedToken = null;
        EndedAt = now;
    }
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
