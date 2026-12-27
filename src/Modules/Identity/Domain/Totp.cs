using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace Origin.Modules.Identity.Domain;

/// <summary>
/// RFC 6238 with SHA-1, six digits and 30 seconds, allowing one step of clock difference either way. It returns
/// the step that matched, so that a code can be accepted only once. Identity's own check does not tell.
/// </summary>
internal static class Totp
{
    private const int StepSeconds = 30;
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    public static long? Match(string base32Secret, string code, DateTimeOffset now)
    {
        var secret = DecodeBase32(base32Secret);
        var submitted = Encoding.UTF8.GetBytes(code.Replace(" ", "", StringComparison.Ordinal));
        var current = now.ToUnixTimeSeconds() / StepSeconds;
        long? matched = null;
        for (var step = current - 1; step <= current + 1; step++)
        {
            if (CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(Code(secret, step)), submitted))
                matched = step;
        }

        return matched;
    }

    public static string Code(ReadOnlySpan<byte> secret, long step)
    {
        Span<byte> counter = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
#pragma warning disable CA5350, S4790 // RFC 6238 and the common authenticator apps use HMAC-SHA-1.
        var mac = HMACSHA1.HashData(secret, counter);
#pragma warning restore CA5350, S4790
        var value = BinaryPrimitives.ReadInt32BigEndian(mac.AsSpan(mac[^1] & 0x0f)) & int.MaxValue;
        return (value % 1_000_000).ToString("D6", System.Globalization.CultureInfo.InvariantCulture);
    }

    public static byte[] DecodeBase32(string value)
    {
        var bytes = new List<byte>(value.Length * 5 / 8);
        int buffer = 0, bits = 0;
        foreach (var character in value.ToUpperInvariant())
        {
            buffer = ((buffer << 5) | Alphabet.IndexOf(character, StringComparison.Ordinal)) & 0xffff;
            bits += 5;
            if (bits >= 8)
            {
                bits -= 8;
                bytes.Add((byte)(buffer >> bits));
            }
        }

        return [.. bytes];
    }
}
