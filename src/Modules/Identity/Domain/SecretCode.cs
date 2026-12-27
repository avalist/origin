using System.Security.Cryptography;
using System.Text;

namespace Origin.Modules.Identity.Domain;

/// <summary>
/// A random code that is shown once and stored only as its hash. A plain SHA-256 is enough because the code is
/// random and long, unlike a password.
/// </summary>
internal static class SecretCode
{
    public static string Create(int bytes) => Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(bytes));

    public static byte[] Hash(string code) => SHA256.HashData(Encoding.UTF8.GetBytes(code));
}
