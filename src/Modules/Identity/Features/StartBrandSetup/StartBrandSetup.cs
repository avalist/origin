using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.StartBrandSetup;

/// <summary>Starts first setup without a typed code. No endpoint of this module sends it.</summary>
internal sealed record StartBrandSetupCommand(string Email) : ICommand<Result<SessionStarted>>;

internal sealed class StartBrandSetupCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, IActorContext actor, TimeProvider time)
    : ICommandHandler<StartBrandSetupCommand, Result<SessionStarted>>
{
    public async Task<Result<SessionStarted>> Handle(
        StartBrandSetupCommand request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        try
        {
            return await StartAsync(email, cancellationToken);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            // A parallel request created the account first, so the second try finds it.
            context.ChangeTracker.Clear();
            return await StartAsync(email, cancellationToken);
        }
    }

    private async Task<Result<SessionStarted>> StartAsync(string email, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var normalized = accounts.NormalizeEmail(email);
        // Locks the account before reading it, so that a reset cannot land between the check and the session.
        var locked = await context.Users.Where(user => user.NormalizedEmail == normalized).ExecuteUpdateAsync(
            user => user.SetProperty(row => row.LastAuthenticatorStep, row => row.LastAuthenticatorStep),
            cancellationToken);
        var account = await accounts.FindByEmailAsync(email);
        // A parallel request created the account after the lock found nothing, so it is not locked yet.
        if (account is not null && locked == 0)
            return await RestartAsync();

        if (await context.FindBrandStateAsync(account, cancellationToken) != BrandAccountState.New)
            return SignInError.Failed();

        if (account is null)
        {
            account = new Account { Id = Guid.CreateVersion7(), UserName = email, Email = email };
            var created = await accounts.CreateAsync(account);
            if (created.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.InvalidEmail)))
                return SignInError.Failed();
            if (created.Errors.Any(error => error.Code is nameof(IdentityErrorDescriber.DuplicateEmail)
                    or nameof(IdentityErrorDescriber.DuplicateUserName)))
                return await RestartAsync();

            created.EnsureSucceeded();
        }

        // The existing enrollment step uses up a setup code. This one is never shown to anyone.
        await context.SetupCodes.Where(code => code.AccountId == account.Id).ExecuteDeleteAsync(cancellationToken);
        context.IssueSetupCode(account, time);
        await context.EndSessionAsync(actor.SessionId, time, cancellationToken);
        var started = context.StartSession(AuthArea.Brand, account.Id, SessionStage.Setup, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return started;

        async Task<Result<SessionStarted>> RestartAsync()
        {
            await transaction.RollbackAsync(cancellationToken);
            context.ChangeTracker.Clear();
            return await StartAsync(email, cancellationToken);
        }
    }
}
