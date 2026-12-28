using FluentValidation;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.VerifyCode;

internal sealed record VerifyCodeCommand(string Code) : ICommand<Result<SessionStarted>>
{
    /// <summary>Set by the endpoint, never read from the request body.</summary>
    [JsonIgnore]
    public AuthArea Area { get; init; } = null!;
}

internal sealed class VerifyCodeValidator : AbstractValidator<VerifyCodeCommand>
{
    public VerifyCodeValidator() => RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
}

internal sealed class VerifyCodeCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, IActorContext actor, SecurityMetrics metrics,
    TimeProvider time)
    : ICommandHandler<VerifyCodeCommand, Result<SessionStarted>>
{
    public async Task<Result<SessionStarted>> Handle(VerifyCodeCommand request, CancellationToken cancellationToken)
    {
        var account = (await accounts.FindByIdAsync(actor.AccountId.ToString()!))!;
        if (!await context.ReserveAttemptAsync(account.Id, time.GetUtcNow(), cancellationToken))
            return await RefuseAsync(request.Area, account.Id, "locked", cancellationToken);

        var secret = await accounts.GetAuthenticatorKeyAsync(account);
        var step = secret is null ? null : Totp.Match(secret, request.Code, time.GetUtcNow());
        if (step is null)
            return await RefuseAsync(request.Area, account.Id, "wrong_code", cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockAccountAsync(account.Id, cancellationToken);
        // Only a step newer than the last one is accepted, so a code works once even in parallel requests.
        var unused = await context.Users
            .Where(user => user.Id == account.Id && user.LastAuthenticatorStep < step)
            .ExecuteUpdateAsync(user => user.SetProperty(row => row.LastAuthenticatorStep, step.Value), cancellationToken);
        if (unused != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return await RefuseAsync(request.Area, account.Id, "reused_code", cancellationToken);
        }

        if (!await context.EndSessionAsync(actor.SessionId, time, cancellationToken))
            return SignInError.SessionEnded();

        await context.ClearAttemptsAsync(account.Id, cancellationToken);
        var started = context.StartSession(request.Area, account.Id, SessionStage.Active, time);
        context.AuditAccount(request.Area, request.Area.SignedIn, account.Id, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.SignIn(SignInOutcome.Success);
        return started;
    }

    private async Task<Result<SessionStarted>> RefuseAsync(
        AuthArea area, Guid accountId, string reason, CancellationToken cancellationToken)
    {
        await context.RecordFailureAsync(area, accountId, reason, time, metrics, cancellationToken);
        return SignInError.CodeInvalid();
    }
}

internal sealed class VerifyCodeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapPost($"{area.Path}/verify-code",
                async (VerifyCodeCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Area = area }, cancellationToken)).ToSessionResult(context, area))
            .RequireAuthorization(AuthenticationSetup.MfaPending)
            .AsSecretCheck()
            .Produces<SessionStageResponse>()
            .WithName($"{area.NamePrefix}VerifyCode")
            .WithTags(area.Tag);
}
