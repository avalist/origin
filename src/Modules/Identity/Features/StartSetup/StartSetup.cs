using FluentValidation;
using System.Text.Json.Serialization;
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

internal sealed record StartSetupCommand(string Email, string SetupCode) : ICommand<Result<SessionStarted>>
{
    /// <summary>Set by the endpoint, never read from the request body.</summary>
    [JsonIgnore]
    public AuthArea Area { get; init; } = null!;
}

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
            && request.Area.Admits(await context.IsOperatorAsync(account.Id, cancellationToken))
            && await context.SetupCodes.AnyAsync(
                code => code.AccountId == account.Id && code.CodeHash == hash && code.UsedAt == null && code.ExpiresAt > now,
                cancellationToken);
        if (!valid)
        {
            await context.RecordFailureAsync(request.Area, account.Id, "setup_code_invalid", time, metrics, cancellationToken);
            return SignInError.Failed();
        }

        await context.EndSessionAsync(actor.SessionId, time, cancellationToken);
        var started = context.StartSession(request.Area, account.Id, SessionStage.Setup, time);
        await context.SaveChangesAsync(cancellationToken);
        return started;
    }
}

internal sealed class StartSetupEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapPost($"{area.Path}/setup",
                async (StartSetupCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Area = area }, cancellationToken)).ToSessionResult(context, area))
            .AllowAnonymous()
            .AsSecretCheck()
            .Produces<SessionStageResponse>()
            .WithName($"{area.NamePrefix}StartSetup")
            .WithTags(area.Tag);
}
