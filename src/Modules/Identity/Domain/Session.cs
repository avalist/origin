namespace Origin.Modules.Identity.Domain;

internal enum SessionStage
{
    MfaRequired,
    Enrolling,
    Setup,
    Active
}

/// <summary>Which portal a session belongs to. It works in that area only.</summary>
internal enum SessionAudience
{
    Admin,
    Brand
}

internal sealed class Session
{
    private const int TokenBytes = 32;

    private static readonly TimeSpan SignInLifetime = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan ActiveLifetime = TimeSpan.FromHours(8);
    private static readonly TimeSpan IdleLimit = TimeSpan.FromMinutes(30);
    private static readonly TimeSpan ActivityPrecision = TimeSpan.FromMinutes(1);

    private Session()
    {
    }

    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }

    /// <summary>The cookie holds the token. Only its hash is stored.</summary>
    public byte[] TokenHash { get; private init; } = null!;

    public SessionStage Stage { get; private init; }
    public SessionAudience Audience { get; private init; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset LastActivityAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? RevokedAt { get; init; }

    /// <summary>Encrypted. Set only while a new authenticator waits for its first correct code.</summary>
    public string? PendingAuthenticatorSecret { get; init; }

    /// <summary>Every sign-in step starts a new session with a new token.</summary>
    public static (string Token, Session Session) Start(
        Guid accountId, SessionStage stage, SessionAudience audience, DateTimeOffset now)
    {
        var token = SecretCode.Create(TokenBytes);
        return (token, new Session
        {
            Id = Guid.CreateVersion7(now),
            AccountId = accountId,
            TokenHash = SecretCode.Hash(token),
            Stage = stage,
            Audience = audience,
            CreatedAt = now,
            LastActivityAt = now,
            ExpiresAt = now + (stage == SessionStage.Active ? ActiveLifetime : SignInLifetime)
        });
    }

    /// <summary>When the session ends if nothing else happens.</summary>
    public DateTimeOffset EndsAt =>
        Stage == SessionStage.Active && LastActivityAt + IdleLimit < ExpiresAt ? LastActivityAt + IdleLimit : ExpiresAt;

    public bool IsUsable(DateTimeOffset now) => RevokedAt is null && now < EndsAt;

    /// <summary>Activity is saved at most once a minute.</summary>
    public bool ShouldRecordActivity(DateTimeOffset now) => now - LastActivityAt >= ActivityPrecision;
}
