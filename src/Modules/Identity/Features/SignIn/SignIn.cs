using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.SignIn;

internal sealed record SignInCommand(string Email, string Password) : ICommand<Result<SessionStarted>>;

internal sealed class SignInValidator : AbstractValidator<SignInCommand>
{
    public SignInValidator()
    {
        RuleFor(command => command.Email).NotEmpty().MaximumLength(254);
        RuleFor(command => command.Password).NotEmpty().MaximumLength(128);
    }
}

internal sealed class SignInCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, PasswordDecoy decoy, IActorContext actor,
    SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<SignInCommand, Result<SessionStarted>>
{
    public async Task<Result<SessionStarted>> Handle(SignInCommand request, CancellationToken cancellationToken)
    {
        var account = await accounts.FindByEmailAsync(request.Email.Trim());
        if (account is null)
        {
            // An unknown email is only counted.
            decoy.Check(request.Password);
            metrics.SignIn(SignInOutcome.Failed);
            return SignInError.Failed();
        }

        var refusal = await RefusalAsync(account, cancellationToken);
        if (refusal is not null)
            decoy.Check(request.Password);
        else if (!await accounts.CheckPasswordAsync(account, request.Password))
            refusal = "wrong_password";

        if (refusal is not null)
        {
            await context.RecordFailureAsync(account.Id, refusal, time, metrics, cancellationToken);
            return SignInError.Failed();
        }

        await context.ReleaseAttemptAsync(account.Id, cancellationToken);
        await context.EndSessionAsync(actor.SessionId, time, cancellationToken);
        var started = context.StartSession(account.Id, SessionStage.MfaRequired, time);
        await context.SaveChangesAsync(cancellationToken);
        return started;
    }

    /// <summary>Why the password is not even checked, or null after counting this attempt.</summary>
    private async Task<string?> RefusalAsync(Account account, CancellationToken cancellationToken)
    {
        if (account.RevokedAt is not null)
            return "revoked";
        if (!await context.IsOperatorAsync(account.Id, cancellationToken))
            return "not_operator";
        if (account.PasswordHash is null || !account.TwoFactorEnabled)
            return "not_set_up";

        return await context.ReserveAttemptAsync(account.Id, time.GetUtcNow(), cancellationToken) ? null : "locked";
    }
}

internal sealed class SignInEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{AuthEndpoints.Path}/sign-in",
                async (SignInCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToSessionResult(context))
            .AllowAnonymous()
            .AsSecretCheck()
            .Produces<SessionStageResponse>()
            .WithName("SignIn")
            .WithTags(AuthEndpoints.Tag);
}
