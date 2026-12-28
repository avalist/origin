using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.ResetOperator;

internal sealed record ResetOperatorCommand(string Email, string PerformedBy, string Reason)
    : ICommand<Result<SetupCodeIssued>>, IOperatorChange;

internal sealed class ResetOperatorValidator : OperatorChangeValidator<ResetOperatorCommand>;

internal sealed class ResetOperatorCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, TimeProvider time)
    : ICommandHandler<ResetOperatorCommand, Result<SetupCodeIssued>>
{
    public async Task<Result<SetupCodeIssued>> Handle(ResetOperatorCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var account = await accounts.FindByEmailAsync(request.Email.Trim());
        if (account is null)
            return OperatorError.NotFound();
        if (account.RevokedAt is not null)
            return OperatorError.Revoked();

        // Without clearing the password, a stolen one would be enough to enroll a new authenticator.
        account.PasswordHash = null;
        account.TwoFactorEnabled = false;
        (await accounts.UpdateSecurityStampAsync(account)).EnsureSucceeded();
        await context.UserTokens.Where(token => token.UserId == account.Id).ExecuteDeleteAsync(cancellationToken);
        await context.RemoveCodesAndSessionsAsync(account.Id, time, cancellationToken);
        await context.Users.Where(row => row.Id == account.Id).ExecuteUpdateAsync(
            row => row.SetProperty(user => user.AccessFailedCount, 0).SetProperty(user => user.LockoutEnd, (DateTimeOffset?)null),
            cancellationToken);

        var issued = context.IssueSetupCode(account, time);
        await context.AuditChangeAsync(
            AuditActions.OperatorReset, AuditActions.BrandUserReset, account, request, time, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return issued;
    }
}
