using System.Security.Cryptography;
using System.Text;

namespace Origin.Modules.Seller.Domain;

/// <summary>One version of the seller agreement. A released version is never edited, so a change needs a new one.</summary>
/// <param name="Number">Counts up from 1.</param>
/// <param name="Date">The day the version was released.</param>
/// <param name="Fingerprint">The SHA-256 of the text, in lower-case hex.</param>
/// <param name="IsPlaceholder">Has no legal effect, so it cannot be accepted outside Development.</param>
/// <param name="Text">What the owner is shown.</param>
internal sealed record AgreementVersion(int Number, DateOnly Date, string Fingerprint, bool IsPlaceholder, string Text)
{
    public const int FingerprintLength = 64;

    public static string FingerprintOf(string text) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(text)));
}

/// <summary>The versions of the agreement, oldest first. The last one is current.</summary>
internal sealed class AgreementVersions(IReadOnlyList<AgreementVersion> versions)
{
    /// <summary>The texts are the files in the Agreements folder.</summary>
    public static AgreementVersions Released { get; } = new(
    [
        Read(1, new DateOnly(2026, 12, 29), "64ec9193d35aedbe16c80113da452da5c5e72186d8435c28ea01f7fefc622cc6", isPlaceholder: true)
    ]);

    public IReadOnlyList<AgreementVersion> All => versions;

    public AgreementVersion Current => versions[^1];

    private static AgreementVersion Read(int number, DateOnly date, string fingerprint, bool isPlaceholder)
    {
        using var file = typeof(AgreementVersions).Assembly.GetManifestResourceStream($"agreement-{number}.txt")
            ?? throw new InvalidOperationException($"The text of agreement version {number} is missing.");
        using var content = new MemoryStream();
        file.CopyTo(content);
        return new(number, date, fingerprint, isPlaceholder, Encoding.UTF8.GetString(content.ToArray()));
    }
}
