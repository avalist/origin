using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>
/// The secret part of an invitation link. It is stored only hashed, to find the invitation, and encrypted, so that a
/// retried email carries the same link. The API and the worker share the keys.
/// </summary>
internal sealed class InvitationTokens(IDataProtectionProvider protection)
{
    private readonly IDataProtector _protector = protection.CreateProtector("Origin.Seller.InvitationToken");

    public (byte[] Hash, string Encrypted) Create()
    {
        var token = Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(32));
        return (Hash(token), _protector.Protect(token));
    }

    public string Decrypt(string encrypted) => _protector.Unprotect(encrypted);

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
