using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.DeleteConsumerMail;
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

    /// <summary>The same for the account to which a provider account is connected. Returns null if there is none.</summary>
    public static async Task<Guid?> LockConsumerAsync(
        this IdentityDbContext context, ProviderAccount account, CancellationToken cancellationToken)
    {
        var logins = context.ConsumerLogins.Where(row => row.Provider == account.Provider && row.Subject == account.Subject);
        var id = await logins.Select(row => (Guid?)row.ConsumerId).SingleOrDefaultAsync(cancellationToken);
        if (id is null || !await context.LockConsumerAsync(id.Value, cancellationToken))
            return null;

        // It can have been disconnected while this waited for the lock.
        return await logins.AnyAsync(row => row.ConsumerId == id, cancellationToken) ? id : null;
    }

    /// <summary>
    /// The same for a change that needs a fresh sign-in. Fails if the sign-in is too old, or if the session ended while
    /// this waited for the lock.
    /// </summary>
    public static async Task<Result> LockFreshConsumerAsync(
        this IdentityDbContext context, ConsumerSession session, DateTimeOffset now, CancellationToken cancellationToken)
    {
        if (!await context.LockConsumerAsync(session.ConsumerId, cancellationToken)
            || !await context.ConsumerSessions.AnyAsync(row => row.Id == session.Id, cancellationToken))
            return Result.Failure(SignInError.SessionEnded());

        return session.IsFresh(now) ? Result.Success() : Result.Failure(ConsumerError.NotFresh());
    }

    /// <summary>Adds a last message to an address that the account gives up. The caller saves it.</summary>
    public static void AddNotice(
        this IdentityDbContext context, string kind, string address, RecoverySettings recovery, TimeProvider time)
    {
        var now = time.GetUtcNow();
        var notice = new ConsumerNotice { Id = Guid.CreateVersion7(now), Kind = kind, Address = address, CreatedAt = now };
        context.Add(notice);
        context.AppendEvent(new ConsumerMailRequested(notice.Id), recovery, time);
        context.AppendEvent(new ConsumerMailDue(notice.Id), recovery, time, now + ConsumerNotice.Retention);
    }

    /// <summary>Connects a provider account. Returns false if it, or another one of this provider, is already connected.</summary>
    public static async Task<bool> AddLoginAsync(
        this IdentityDbContext context, Guid consumerId, ProviderAccount account, DateTimeOffset now,
        CancellationToken cancellationToken) =>
        await context.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO identity.consumer_logins (provider, subject, consumer_id, created_at)
            VALUES ({account.Provider}, {account.Subject}, {consumerId}, {now})
            ON CONFLICT DO NOTHING
            """, cancellationToken) == 1;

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
