namespace Origin.Modules.Identity.Domain;

internal sealed class SetupCode
{
    private const int Bytes = 16;

    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private SetupCode()
    {
    }

    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }
    public byte[] CodeHash { get; private init; } = null!;
    public DateTimeOffset ExpiresAt { get; private init; }
    public DateTimeOffset? UsedAt { get; init; }

    public static byte[] Hash(string code) => SecretCode.Hash(code.Trim().ToLowerInvariant());

    /// <summary>Returns the code to show once, and the record that stores only its hash.</summary>
    public static (string Code, SetupCode Record) Issue(Guid accountId, DateTimeOffset now)
    {
        var code = SecretCode.Create(Bytes);
        return (code, new SetupCode
        {
            Id = Guid.CreateVersion7(now),
            AccountId = accountId,
            CodeHash = Hash(code),
            ExpiresAt = now + Lifetime
        });
    }
}
