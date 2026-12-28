using FluentValidation;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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

namespace Origin.Modules.Identity.Features.UseRecoveryCode;

internal sealed record UseRecoveryCodeCommand(string Code) : ICommand<Result<SessionStarted>>
{
    /// <summary>Set by the endpoint, never read from the request body.</summary>
    [JsonIgnore]
    public AuthArea Area { get; init; } = null!;
}

internal sealed class UseRecoveryCodeValidator : AbstractValidator<UseRecoveryCodeCommand>
{
    public UseRecoveryCodeValidator() => RuleFor(command => command.Code).NotEmpty().MaximumLength(64);
}

/// <summary>A recovery code only allows enrolling a new authenticator. It never grants access by itself.</summary>
internal sealed class UseRecoveryCodeCommandHandler(
    IdentityDbContext context, IActorContext actor, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<UseRecoveryCodeCommand, Result<SessionStarted>>
{
    public async Task<Result<SessionStarted>> Handle(UseRecoveryCodeCommand request, CancellationToken cancellationToken)
    {
        var accountId = actor.AccountId!.Value;
        var now = time.GetUtcNow();
        if (!await context.ReserveAttemptAsync(accountId, now, cancellationToken))
            return await RefuseAsync(request.Area, accountId, "locked", cancellationToken);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockAccountAsync(accountId, cancellationToken);
        var hash = RecoveryCode.Hash(request.Code);
        var used = await context.RecoveryCodes
            .Where(code => code.AccountId == accountId && code.CodeHash == hash && code.UsedAt == null)
            .ExecuteUpdateAsync(code => code.SetProperty(row => row.UsedAt, now), cancellationToken);
        if (used != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            return await RefuseAsync(request.Area, accountId, "recovery_code_invalid", cancellationToken);
        }

        if (!await context.EndSessionAsync(actor.SessionId, time, cancellationToken))
            return SignInError.SessionEnded();

        await context.ReleaseAttemptAsync(accountId, cancellationToken);
        var started = context.StartSession(request.Area, accountId, SessionStage.Enrolling, time);
        context.AuditAccount(request.Area, request.Area.RecoveryCodeUsed, accountId, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return started;
    }

    private async Task<Result<SessionStarted>> RefuseAsync(
        AuthArea area, Guid accountId, string reason, CancellationToken cancellationToken)
    {
        await context.RecordFailureAsync(area, accountId, reason, time, metrics, cancellationToken);
        return SignInError.CodeInvalid();
    }
}

internal sealed class UseRecoveryCodeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapPost($"{area.Path}/recovery-code",
                async (UseRecoveryCodeCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Area = area }, cancellationToken)).ToSessionResult(context, area))
            .RequireAuthorization(AuthenticationSetup.MfaPending)
            .AsSecretCheck()
            .Produces<SessionStageResponse>()
            .WithName($"{area.NamePrefix}UseRecoveryCode")
            .WithTags(area.Tag);
}
