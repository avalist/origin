namespace Origin.Modules.Identity.Domain;

/// <summary>
/// A code of six digits that was sent to an address. The row stays for a day, also after use, unless an account
/// is deleted. <see cref="ConsumerCodeCount"/> counts it for the limit of the address.
/// </summary>
internal sealed class ConsumerCode
{
    public const int TryLimit = 5;

    public const int HourLimit = 5;

    public const int DayLimit = 10;

    /// <summary>How long a code works.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    /// <summary>How long the row is kept.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(1);

    /// <summary>It signs in, and opens an account if the address has none.</summary>
    public const string SignIn = "sign_in";

    /// <summary>It gives the account that asked for it this address.</summary>
    public const string ChangeEmail = "change_email";

    private const int BrowserTokenBytes = 32;

    private ConsumerCode()
    {
    }

    public Guid Id { get; private init; }

    public string Purpose { get; private init; } = null!;

    /// <summary>The account whose email changes. Null for signing in.</summary>
    public Guid? ConsumerId { get; private init; }

    /// <summary>Lower case.</summary>
    public string Email { get; private init; } = null!;

    /// <summary>Encrypted. A hash of six digits would be easy to reverse.</summary>
    public string ProtectedCode { get; private init; } = null!;

    /// <summary>The code works only in the browser whose cookie holds the token with this hash.</summary>
    public byte[] BrowserHash { get; private init; } = null!;

    /// <summary>
    /// Whether the person asked for this code to go on with a provider. Only then does opening an account with it
    /// connect that provider too.
    /// </summary>
    public bool WithProvider { get; private init; }

    public int Tries { get; init; }
    public DateTimeOffset CreatedAt { get; private init; }

    /// <summary>Moved forward when another code replaces this one.</summary>
    public DateTimeOffset ExpiresAt { get; private init; }

    public DateTimeOffset? UsedAt { get; init; }

    public static (string BrowserToken, ConsumerCode Code) Create(
        string email, string protectedCode, DateTimeOffset now, bool withProvider = false, Guid? consumerId = null)
    {
        var token = SecretCode.Create(BrowserTokenBytes);
        return (token, new ConsumerCode
        {
            Id = Guid.CreateVersion7(now),
            Purpose = consumerId is null ? SignIn : ChangeEmail,
            ConsumerId = consumerId,
            Email = email,
            ProtectedCode = protectedCode,
            BrowserHash = SecretCode.Hash(token),
            WithProvider = withProvider,
            CreatedAt = now,
            ExpiresAt = now + Lifetime
        });
    }

    public bool IsUsable(DateTimeOffset now) => UsedAt is null && now < ExpiresAt && Tries < TryLimit;
}
