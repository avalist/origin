using Microsoft.EntityFrameworkCore;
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
}
