using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

internal sealed class OperatorDirectory(IdentityDbContext context) : IOperatorDirectory
{
    public async Task<IReadOnlyList<Guid>> ListActiveAsync(CancellationToken cancellationToken) =>
        await Active().OrderBy(user => user.Id).Select(user => user.Id).ToListAsync(cancellationToken);

    public Task<string?> FindActiveEmailAsync(Guid accountId, CancellationToken cancellationToken) =>
        Active().Where(user => user.Id == accountId).Select(user => user.Email).SingleOrDefaultAsync(cancellationToken);

    private IQueryable<Account> Active() => context.Users.AsNoTracking().Where(user => user.RevokedAt == null
        && context.UserRoles.Any(userRole => userRole.UserId == user.Id
            && context.Roles.Any(role => role.Id == userRole.RoleId && role.Name == RoleNames.Operator)));
}
