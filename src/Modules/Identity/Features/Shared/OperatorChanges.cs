using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.Shared;

/// <summary>The steps that more than one operator command takes, inside its own transaction.</summary>
internal static class OperatorChanges
{
    public static SetupCodeIssued IssueSetupCode(this IdentityDbContext context, Account account, TimeProvider time)
    {
        var (code, record) = SetupCode.Issue(account.Id, time.GetUtcNow());
        context.SetupCodes.Add(record);
        return new SetupCodeIssued(code, record.ExpiresAt);
    }

    public static async Task RemoveCodesAndSessionsAsync(
        this IdentityDbContext context, Guid accountId, TimeProvider time, CancellationToken cancellationToken)
    {
        await context.SetupCodes.Where(code => code.AccountId == accountId).ExecuteDeleteAsync(cancellationToken);
        await context.RecoveryCodes.Where(code => code.AccountId == accountId).ExecuteDeleteAsync(cancellationToken);
        var now = time.GetUtcNow();
        await context.Sessions.Where(session => session.AccountId == accountId && session.RevokedAt == null)
            .ExecuteUpdateAsync(session => session.SetProperty(row => row.RevokedAt, now), cancellationToken);
    }

    /// <summary>Audits a server command under the kind of account it changed.</summary>
    public static async Task AuditChangeAsync(
        this IdentityDbContext context, string operatorAction, string brandUserAction, Account account,
        IOperatorChange change, TimeProvider time, CancellationToken cancellationToken)
    {
        var area = await context.IsOperatorAsync(account.Id, cancellationToken) ? AuthArea.Admin : AuthArea.Brand;
        var action = area == AuthArea.Admin ? operatorAction : brandUserAction;
        context.AuditServerCommand(action, area, account, change, time);
    }

    public static void AuditServerCommand(
        this IdentityDbContext context, string action, AuthArea area, Account account, IOperatorChange change,
        TimeProvider time)
    {
        // The name is what the caller declared. Access to the server is the control.
        var actor = new AuditActor("server_command", change.PerformedBy.Trim());
        var target = new AuditTarget(area.AccountType, account.Id.ToString());
        var entry = new AuditEntry(action, actor, target, AuditOutcome.Success) { Reason = change.Reason.Trim() };
        context.AppendAudit(entry, time);
    }

    /// <summary>Throwing rolls the transaction back. Only the codes are kept, because descriptions repeat input.</summary>
    public static void EnsureSucceeded(this IdentityResult result)
    {
        if (!result.Succeeded)
            throw new InvalidOperationException(
                $"Identity refused the change: {string.Join(", ", result.Errors.Select(error => error.Code))}.");
    }
}
