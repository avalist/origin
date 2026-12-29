using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

internal sealed class BrandOwners(SellerDbContext context, IBrandAccounts accounts) : IBrandOwners
{
    public async Task<string?> FindEmailAsync(Guid brandId, CancellationToken cancellationToken)
    {
        var accountId = await context.Memberships
            .Where(row => row.BrandId == brandId && row.Role == BrandRoles.Owner && row.EndedAt == null)
            .Select(row => (Guid?)row.AccountId).SingleOrDefaultAsync(cancellationToken);
        if (accountId is not { } id
            || !(await accounts.FindEmailsAsync([id], cancellationToken)).TryGetValue(id, out var email))
            return null;

        // The membership stays when an account is revoked on the server.
        var account = await accounts.FindAsync(email, cancellationToken);
        return account.State == BrandAccountState.Unavailable ? null : email;
    }
}
