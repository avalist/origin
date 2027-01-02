using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Origin.Modules.Identity.Domain;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>Recognizes an address without storing it, for the limit of codes.</summary>
internal sealed class ConsumerAddressHashes(IdentityDbContext context, IDataProtectionProvider protection)
{
    private const int KeyBytes = 32;

    private readonly IDataProtector _protector = protection.CreateProtector("Origin.Identity.ConsumerAddressKey");

    /// <param name="email">Normalized, or the same address gives another hash.</param>
    public async Task<byte[]> HashAsync(string email, CancellationToken cancellationToken) =>
        HMACSHA256.HashData(await ReadKeyAsync(cancellationToken), Encoding.UTF8.GetBytes(email));

    private async Task<byte[]> ReadKeyAsync(CancellationToken cancellationToken)
    {
        var keys = context.ConsumerAddressKeys.AsNoTracking()
            .Where(row => row.Id == ConsumerAddressKey.OnlyId).Select(row => row.ProtectedKey);
        var stored = await keys.SingleOrDefaultAsync(cancellationToken);
        if (stored is null)
        {
            // Another request can add it at the same moment. Its key then counts for both.
            var added = _protector.Protect(RandomNumberGenerator.GetBytes(KeyBytes));
            await context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO identity.consumer_address_keys (id, protected_key) VALUES ({ConsumerAddressKey.OnlyId}, {added})
                ON CONFLICT DO NOTHING
                """, cancellationToken);
            stored = await keys.SingleAsync(cancellationToken);
        }

        return _protector.Unprotect(stored);
    }
}
