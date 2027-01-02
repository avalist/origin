namespace Origin.Modules.Identity.Domain;

/// <summary>A browser in which a consumer is signed in. A session that ends is deleted.</summary>
internal sealed class ConsumerSession
{
    /// <summary>How long a session lasts after signing in, also if it is used every day.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromDays(90);

    public static readonly TimeSpan IdleLimit = TimeSpan.FromDays(30);

    private const int TokenBytes = 32;

    private static readonly TimeSpan FreshTime = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan UsePrecision = TimeSpan.FromHours(1);

    private ConsumerSession()
    {
    }

    public Guid Id { get; private init; }
    public Guid ConsumerId { get; private init; }

    /// <summary>The cookie holds the token. Only its hash is stored.</summary>
    public byte[] TokenHash { get; private init; } = null!;

    public DateTimeOffset SignedInAt { get; private init; }
    public DateTimeOffset LastUsedAt { get; private init; }
    public DateTimeOffset ExpiresAt { get; private init; }

    public static (string Token, ConsumerSession Session) Start(Guid consumerId, DateTimeOffset now)
    {
        var token = SecretCode.Create(TokenBytes);
        return (token, new ConsumerSession
        {
            Id = Guid.CreateVersion7(now),
            ConsumerId = consumerId,
            TokenHash = SecretCode.Hash(token),
            SignedInAt = now,
            LastUsedAt = now,
            ExpiresAt = now + Lifetime
        });
    }

    /// <summary>Until then the consumer can change how they sign in, or delete the account.</summary>
    public DateTimeOffset FreshUntil => SignedInAt + FreshTime;

    public bool IsUsable(DateTimeOffset now) => now < ExpiresAt && now < LastUsedAt + IdleLimit;

    public bool IsFresh(DateTimeOffset now) => now < FreshUntil;

    /// <summary>Use is saved at most once an hour.</summary>
    public bool ShouldRecordUse(DateTimeOffset now) => now - LastUsedAt >= UsePrecision;
}
