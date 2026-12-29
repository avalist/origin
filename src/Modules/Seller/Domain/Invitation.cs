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

    private Invitation()
    {
    }

    public Guid Id { get; private init; }
    public Guid BrandId { get; private init; }
    public string Role { get; private init; } = null!;
    public string Email { get; private init; } = null!;
    public string NormalizedEmail { get; private init; } = null!;
    public string[] Rights { get; private init; } = null!;

    /// <summary>One after the first issue. Each resend raises it and replaces the link.</summary>
    public int IssueNumber { get; private set; }

    /// <summary>Empty until the first issue.</summary>
    public byte[] TokenHash { get; private set; } = [];

    /// <summary>Null once the invitation has ended.</summary>
    public string? EncryptedToken { get; private set; }

    public DateTimeOffset ExpiresAt { get; private set; }
    public string Status { get; private set; } = InvitationStatus.Pending;
    public Guid InvitedBy { get; private init; }

    /// <summary>Why the owner is being changed.</summary>
    public string? Reason { get; private init; }

    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset? EndedAt { get; private set; }

    public const int DaysValid = 7;

    /// <summary>The same as Identity's normalization of account addresses.</summary>
    public static string Normalize(string email) => email.Normalize().ToUpperInvariant();

    /// <summary>Use <see cref="BrandTeam.InviteStaff"/>, which checks the team first.</summary>
    internal static Invitation ForStaff(
        Guid brandId, string email, string[] rights, Guid invitedBy, DateTimeOffset now) =>
        Create(brandId, BrandRoles.Staff, email, rights, null, invitedBy, now);

    /// <summary>Use <see cref="BrandTeam.InviteOwner"/>, which checks the team first.</summary>
    internal static Invitation ForOwner(
        Guid brandId, string email, string? reason, Guid invitedBy, DateTimeOffset now) =>
        Create(brandId, BrandRoles.Owner, email, [], reason?.Trim(), invitedBy, now);

    public bool IsExpired(DateTimeOffset now) => ExpiresAt <= now;

    /// <summary>Gives the invitation a new link, restarts its days and stops the old link.</summary>
    public void Issue(byte[] tokenHash, string encryptedToken, DateTimeOffset now)
    {
        ThrowIfEnded();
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
        ThrowIfEnded();
        Status = status;
        EncryptedToken = null;
        EndedAt = now;
    }

    /// <summary>Callers look only for waiting invitations, so this is a mistake in the code.</summary>
    private void ThrowIfEnded()
    {
        if (Status != InvitationStatus.Pending)
            throw new InvalidOperationException("The invitation has ended.");
    }

    private static Invitation Create(
        Guid brandId, string role, string email, string[] rights, string? reason, Guid invitedBy,
        DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = brandId,
        Role = role,
        Email = email.Trim(),
        NormalizedEmail = Normalize(email.Trim()),
        Rights = rights,
        InvitedBy = invitedBy,
        Reason = reason,
        CreatedAt = now
    };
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
