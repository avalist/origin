using Microsoft.EntityFrameworkCore;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// The lockout, shared by all instances. An attempt is counted by a conditional update before the secret is
/// checked, so parallel guesses cannot pass the limit. Identity's lockout loses counts from parallel requests.
/// Call these outside a transaction: a failed attempt must stay counted.
/// </summary>
internal static class SignInAttempts
{
    private const int Limit = 5;

    private static readonly TimeSpan LockoutTime = TimeSpan.FromMinutes(15);

    /// <summary>Returns false when the account is locked.</summary>
    public static async Task<bool> ReserveAttemptAsync(
        this IdentityDbContext context, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        await context.Users.Where(user => user.Id == accountId && user.LockoutEnd <= now)
            .ExecuteUpdateAsync(Clear, cancellationToken);

        var until = (DateTimeOffset?)(now + LockoutTime);
        return await context.Users
            .Where(user => user.Id == accountId && user.LockoutEnd == null && user.AccessFailedCount < Limit)
            .ExecuteUpdateAsync(
                user => user
                    .SetProperty(row => row.AccessFailedCount, row => row.AccessFailedCount + 1)
                    .SetProperty(row => row.LockoutEnd, row => row.AccessFailedCount >= Limit - 1 ? until : null),
                cancellationToken) == 1;
    }

    /// <summary>Gives back an attempt whose step succeeded. Earlier failures stay counted.</summary>
    public static Task ReleaseAttemptAsync(
        this IdentityDbContext context, Guid accountId, CancellationToken cancellationToken) =>
        context.Users.Where(user => user.Id == accountId && user.AccessFailedCount > 0).ExecuteUpdateAsync(
            user => user
                .SetProperty(row => row.AccessFailedCount, row => row.AccessFailedCount - 1)
                .SetProperty(row => row.LockoutEnd, (DateTimeOffset?)null),
            cancellationToken);

    public static Task ClearAttemptsAsync(
        this IdentityDbContext context, Guid accountId, CancellationToken cancellationToken) =>
        context.Users.Where(user => user.Id == accountId).ExecuteUpdateAsync(Clear, cancellationToken);

    private static void Clear(Microsoft.EntityFrameworkCore.Query.UpdateSettersBuilder<Account> user) => user
        .SetProperty(row => row.AccessFailedCount, 0)
        .SetProperty(row => row.LockoutEnd, (DateTimeOffset?)null);
}
