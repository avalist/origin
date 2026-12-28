using Microsoft.AspNetCore.Identity;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.AddOperator;

internal sealed record AddOperatorCommand(string Email, string PerformedBy, string Reason)
    : ICommand<Result<SetupCodeIssued>>, IOperatorChange;

internal sealed class AddOperatorValidator : OperatorChangeValidator<AddOperatorCommand>;

internal sealed class AddOperatorCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, TimeProvider time)
    : ICommandHandler<AddOperatorCommand, Result<SetupCodeIssued>>
{
    public async Task<Result<SetupCodeIssued>> Handle(AddOperatorCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await accounts.FindByEmailAsync(email) is not null)
            return OperatorError.AlreadyExists();

        var account = new Account { Id = Guid.CreateVersion7(), UserName = email, Email = email };
        var created = await accounts.CreateAsync(account);
        if (created.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidEmail)))
            return OperatorError.InvalidEmail();

        created.EnsureSucceeded();
        (await accounts.AddToRoleAsync(account, RoleNames.Operator)).EnsureSucceeded();

        var issued = context.IssueSetupCode(account, time);
        context.AuditServerCommand(AuditActions.OperatorAdded, AuthArea.Admin, account, request, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return issued;
    }
}
