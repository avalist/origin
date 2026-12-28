using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.Shared;

/// <summary>A new session. The token goes only into the cookie.</summary>
internal sealed record SessionStarted(string Token, SessionStage Stage);

internal sealed record SessionStageResponse(string Stage);

/// <summary>The steps that the sign-in use cases share.</summary>
internal static class SessionSteps
{
    /// <summary>
    /// Makes the transactions that change one account run one after another, so that they cannot deadlock on its
    /// sessions and codes. Call it first.
    /// </summary>
    public static Task LockAccountAsync(
        this IdentityDbContext context, Guid accountId, CancellationToken cancellationToken) =>
        context.Users.Where(user => user.Id == accountId).ExecuteUpdateAsync(
            user => user.SetProperty(row => row.LastAuthenticatorStep, row => row.LastAuthenticatorStep),
            cancellationToken);

    /// <summary>Returns false when the session had already ended, for example by a parallel request.</summary>
    public static async Task<bool> EndSessionAsync(
        this IdentityDbContext context, Guid? sessionId, TimeProvider time, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        return await context.Sessions.Where(session => session.Id == sessionId && session.RevokedAt == null)
            .ExecuteUpdateAsync(session => session.SetProperty(row => row.RevokedAt, now), cancellationToken) == 1;
    }

    public static SessionStarted StartSession(
        this IdentityDbContext context, AuthArea area, Guid accountId, SessionStage stage, TimeProvider time)
    {
        var (token, session) = Session.Start(accountId, stage, area.Audience, time.GetUtcNow());
        context.Sessions.Add(session);
        return new SessionStarted(token, stage);
    }

    /// <summary>Records the account and a reason code. No email or address is stored.</summary>
    public static void AuditAccount(
        this IdentityDbContext context, AuthArea area, string action, Guid accountId, TimeProvider time,
        AuditOutcome outcome = AuditOutcome.Success, string? reason = null)
    {
        var id = accountId.ToString();
        var entry = new AuditEntry(
            action, new AuditActor(area.AccountType, id), new AuditTarget(area.AccountType, id), outcome)
        {
            Reason = reason
        };
        context.AppendAudit(entry, time);
    }

    public static async Task RecordFailureAsync(
        this IdentityDbContext context, AuthArea area, Guid accountId, string reason, TimeProvider time,
        SecurityMetrics metrics, CancellationToken cancellationToken)
    {
        metrics.SignIn(SignInOutcome.Failed);
        context.AuditAccount(area, area.SignInFailed, accountId, time, AuditOutcome.Failed, reason);
        await context.SaveChangesAsync(cancellationToken);
    }
}
