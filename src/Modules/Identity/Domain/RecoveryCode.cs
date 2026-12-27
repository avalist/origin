namespace Origin.Modules.Identity.Domain;

internal sealed class RecoveryCode
{
    public const int PerAccount = 10;

    private const int Bytes = 10;

    private RecoveryCode()
    {
    }

    public Guid Id { get; private init; }
    public Guid AccountId { get; private init; }
    public byte[] CodeHash { get; private init; } = null!;
    public DateTimeOffset? UsedAt { get; init; }

    /// <summary>Returns the code to show once, and the record that stores only its hash.</summary>
    public static (string Code, RecoveryCode Record) Issue(Guid accountId, DateTimeOffset now)
    {
        var code = SecretCode.Create(Bytes);
        return (code, new RecoveryCode { Id = Guid.CreateVersion7(now), AccountId = accountId, CodeHash = Hash(code) });
    }

    /// <summary>People retype these, so case, spaces and hyphens do not matter.</summary>
    public static byte[] Hash(string code) => SecretCode.Hash(string.Concat(
        code.Where(character => character is not (' ' or '-'))).ToLowerInvariant());
}
