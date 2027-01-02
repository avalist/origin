using Microsoft.EntityFrameworkCore;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.Shared;

/// <summary>The steps that the use cases of consumers share. Call them in a transaction.</summary>
internal static class ConsumerSteps
{
    /// <summary>
    /// Makes the transactions that change one account run one after another. Call it first. Returns null if no account
    /// has this email.
    /// </summary>
    public static async Task<Guid?> LockConsumerAsync(
        this IdentityDbContext context, string email, CancellationToken cancellationToken) =>
        (await context.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM identity.consumers WHERE email = {email} FOR UPDATE""")
            .ToListAsync(cancellationToken)).Cast<Guid?>().SingleOrDefault();

    /// <summary>The same for a known account. Returns false if it is gone.</summary>
    public static async Task<bool> LockConsumerAsync(
        this IdentityDbContext context, Guid id, CancellationToken cancellationToken) =>
        (await context.Database.SqlQuery<Guid>($"""SELECT id AS "Value" FROM identity.consumers WHERE id = {id} FOR UPDATE""")
            .ToListAsync(cancellationToken)).Count == 1;

    /// <summary>
    /// Ends the session of this browser, if there is one, and adds a new one. The caller saves it. The token goes only
    /// into the cookie.
    /// </summary>
    public static async Task<string> StartConsumerSessionAsync(
        this IdentityDbContext context, Guid consumerId, byte[]? currentHash, DateTimeOffset now,
        CancellationToken cancellationToken)
    {
        var idleSince = now - ConsumerSession.IdleLimit;
        await context.ConsumerSessions
            .Where(row => row.TokenHash == currentHash
                || (row.ConsumerId == consumerId && (row.ExpiresAt <= now || row.LastUsedAt <= idleSince)))
            .ExecuteDeleteAsync(cancellationToken);
        var (token, session) = ConsumerSession.Start(consumerId, now);
        context.Add(session);
        return token;
    }
}
