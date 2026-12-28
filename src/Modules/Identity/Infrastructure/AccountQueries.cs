using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

internal static class AccountQueries
{
    public static Task<bool> IsOperatorAsync(
        this IdentityDbContext context, Guid accountId, CancellationToken cancellationToken) =>
        context.UserRoles
            .Where(userRole => userRole.UserId == accountId)
            .Join(context.Roles, userRole => userRole.RoleId, role => role.Id, (_, role) => role.Name)
            .AnyAsync(name => name == RoleNames.Operator, cancellationToken);

    public static async Task<BrandAccountState> FindBrandStateAsync(
        this IdentityDbContext context, Account? account, CancellationToken cancellationToken)
    {
        if (account is null)
            return BrandAccountState.New;
        if (account.RevokedAt is not null || await context.IsOperatorAsync(account.Id, cancellationToken))
            return BrandAccountState.Unavailable;
        // Set when the first setup finishes, and kept by a reset.
        if (!account.EmailConfirmed)
            return BrandAccountState.New;

        return account.PasswordHash is not null && account.TwoFactorEnabled
            ? BrandAccountState.Ready
            : BrandAccountState.Reset;
    }
}
