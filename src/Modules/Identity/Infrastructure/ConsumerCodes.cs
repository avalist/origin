using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>Makes and reads the codes for consumers. The API and the worker, which sends them, share the keys.</summary>
internal sealed class ConsumerCodes(IDataProtectionProvider protection)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Origin.Identity.ConsumerCode");

    public string Create() =>
        _protector.Protect(RandomNumberGenerator.GetInt32(1_000_000).ToString("D6", CultureInfo.InvariantCulture));

    public string Decrypt(string protectedCode) => _protector.Unprotect(protectedCode);

    public bool Matches(string protectedCode, string entered) => CryptographicOperations.FixedTimeEquals(
        Encoding.UTF8.GetBytes(Decrypt(protectedCode)), Encoding.UTF8.GetBytes(entered));
}
