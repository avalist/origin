using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Features.StartBrandSetup;
using Origin.Modules.Identity.Infrastructure;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Features;

internal sealed class BrandAccounts(
    IdentityDbContext context, UserManager<Account> accounts, ISender sender, IHttpContextAccessor accessor)
    : IBrandAccounts
{
    public async Task<BrandAccount> FindAsync(string email, CancellationToken cancellationToken)
    {
        // Setup must read the current state after locking the account.
        var normalized = accounts.NormalizeEmail(email.Trim());
        var account = await context.Users.AsNoTracking()
            .SingleOrDefaultAsync(user => user.NormalizedEmail == normalized, cancellationToken);
        return new(await context.FindBrandStateAsync(account, cancellationToken), account?.Id);
    }

    public async Task<bool> StartSetupAsync(string email, CancellationToken cancellationToken)
    {
        var response = accessor.HttpContext?.Response
            ?? throw new InvalidOperationException("Setup can start only while a request is being answered.");
        var result = await sender.Send(new StartBrandSetupCommand(email), cancellationToken);
        if (!result.TryGetValue(out var started))
            return false;

        SessionCookie.Write(response, AuthArea.Brand.Audience, started.Token);
        return true;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> FindEmailsAsync(
        IReadOnlyCollection<Guid> accountIds, CancellationToken cancellationToken) =>
        await context.Users.AsNoTracking().Where(user => accountIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.Email!, cancellationToken);
}
