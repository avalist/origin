using Microsoft.AspNetCore.Identity;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.RevokeOperator;

internal sealed record RevokeOperatorCommand(string Email, string PerformedBy, string Reason)
    : ICommand<Result>, IOperatorChange;

internal sealed class RevokeOperatorValidator : OperatorChangeValidator<RevokeOperatorCommand>;

internal sealed class RevokeOperatorCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, TimeProvider time)
    : ICommandHandler<RevokeOperatorCommand, Result>
{
    public async Task<Result> Handle(RevokeOperatorCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var account = await accounts.FindByEmailAsync(request.Email.Trim());
        if (account is null)
            return OperatorError.NotFound();
        if (account.RevokedAt is not null)
            return OperatorError.Revoked();

        account.RevokedAt = time.GetUtcNow();
        (await accounts.UpdateSecurityStampAsync(account)).EnsureSucceeded();
        await context.RemoveCodesAndSessionsAsync(account.Id, time, cancellationToken);

        await context.AuditChangeAsync(
            AuditActions.OperatorRevoked, AuditActions.BrandUserRevoked, account, request, time, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}
