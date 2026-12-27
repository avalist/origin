using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.StartSetup;

internal sealed record StartSetupCommand(string Email, string SetupCode) : ICommand<Result<SessionStarted>>;

internal sealed class StartSetupValidator : AbstractValidator<StartSetupCommand>
{
    public StartSetupValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(254);
        RuleFor(command => command.SetupCode).NotEmpty().MaximumLength(64);
    }
}

/// <summary>Starting does not use the code up, so an interrupted setup can begin again. Completing it does.</summary>
internal sealed class StartSetupCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, IActorContext actor, SecurityMetrics metrics,
    TimeProvider time)
    : ICommandHandler<StartSetupCommand, Result<SessionStarted>>
{
    public async Task<Result<SessionStarted>> Handle(StartSetupCommand request, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(request.Email.Trim());
        if (account is null)
        {
            metrics.SignIn(SignInOutcome.Failed);
            return SignInError.Failed();
        }

        var hash = Domain.SetupCode.Hash(request.SetupCode);
        var now = time.GetUtcNow();
        var valid = account.RevokedAt is null
            && await context.IsOperatorAsync(account.Id, cancellationToken)
            && await context.SetupCodes.AnyAsync(
                code => code.AccountId == account.Id && code.CodeHash == hash && code.UsedAt == null && code.ExpiresAt > now,
                cancellationToken);
        if (!valid)
        {
            await context.RecordFailureAsync(account.Id, "setup_code_invalid", time, metrics, cancellationToken);
            return SignInError.Failed();
        }

        await context.EndSessionAsync(actor.SessionId, time, cancellationToken);
        var started = context.StartSession(account.Id, SessionStage.Setup, time);
        await context.SaveChangesAsync(cancellationToken);
        return started;
    }
}

internal sealed class StartSetupEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{AuthEndpoints.Path}/setup",
                async (StartSetupCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToSessionResult(context))
            .AllowAnonymous()
            .AsSecretCheck()
            .Produces<SessionStageResponse>()
            .WithName("StartSetup")
            .WithTags(AuthEndpoints.Tag);
}
