using FluentValidation;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.CompleteEnrollment;

/// <param name="Password">The new password. Required only during first setup.</param>
internal sealed record CompleteEnrollmentCommand(string Code, string? Password = null)
    : ICommand<Result<EnrollmentCompleted>>
{
    /// <summary>Set by the endpoint, never read from the request body.</summary>
    [JsonIgnore]
    public AuthArea Area { get; init; } = null!;
}

internal sealed record EnrollmentCompleted(SessionStarted Session, IReadOnlyList<string> RecoveryCodes);

internal sealed record EnrollmentCompletedResponse(string Stage, IReadOnlyList<string> RecoveryCodes);

internal sealed class CompleteEnrollmentValidator : AbstractValidator<CompleteEnrollmentCommand>
{
    public CompleteEnrollmentValidator()
    {
        RuleFor(command => command.Code).NotEmpty().MaximumLength(16);
        RuleFor(command => command.Password).MaximumLength(128);
    }
}

internal sealed class CompleteEnrollmentCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, IUserStore<Account> store, PendingSecrets secrets,
    IActorContext actor, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<CompleteEnrollmentCommand, Result<EnrollmentCompleted>>
{
    public async Task<Result<EnrollmentCompleted>> Handle(
        CompleteEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var session = await context.Sessions.AsNoTracking().SingleAsync(row => row.Id == actor.SessionId, cancellationToken);
        var now = time.GetUtcNow();
        var secret = session.PendingAuthenticatorSecret is { } stored ? secrets.Unprotect(stored) : null;
        var step = secret is null ? null : Totp.Match(secret, request.Code, now);
        if (step is null)
        {
            await context.RecordFailureAsync(request.Area, session.AccountId, "wrong_code", time, metrics, cancellationToken);
            return SignInError.CodeInvalid();
        }

        var setup = session.Stage == SessionStage.Setup;
        if (setup && request.Password is not { Length: >= 12 })
            return SignInError.PasswordInvalid();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockAccountAsync(session.AccountId, cancellationToken);
        if (!await context.EndSessionAsync(session.Id, time, cancellationToken))
            return SignInError.SessionEnded();

        if (setup && !await UseSetupCodeAsync(session.AccountId, now, cancellationToken))
            return SignInError.CodeInvalid();

        var account = (await accounts.FindByIdAsync(session.AccountId.ToString()))!;
        if (setup)
        {
            // Tells a brand account that never finished setup from one that was reset afterwards.
            account.EmailConfirmed = true;
            (await accounts.RemovePasswordAsync(account)).EnsureSucceeded();
            (await accounts.AddPasswordAsync(account, request.Password!)).EnsureSucceeded();
        }

        await ((IUserAuthenticatorKeyStore<Account>)store).SetAuthenticatorKeyAsync(account, secret!, cancellationToken);
        (await accounts.SetTwoFactorEnabledAsync(account, true)).EnsureSucceeded();
        await context.Users.Where(user => user.Id == account.Id).ExecuteUpdateAsync(
            user => user.SetProperty(row => row.LastAuthenticatorStep, step.Value), cancellationToken);

        // New codes replace the old ones, and every other session ends.
        await context.RemoveCodesAndSessionsAsync(account.Id, time, cancellationToken);
        var recovery = Enumerable.Range(0, RecoveryCode.PerAccount)
            .Select(_ => RecoveryCode.Issue(account.Id, now)).ToList();
        context.RecoveryCodes.AddRange(recovery.Select(code => code.Record));
        await context.ClearAttemptsAsync(account.Id, cancellationToken);
        var started = context.StartSession(request.Area, account.Id, SessionStage.Active, time);
        context.AuditAccount(request.Area, request.Area.AuthenticatorEnrolled, account.Id, time);
        context.AuditAccount(request.Area, request.Area.SignedIn, account.Id, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.SignIn(SignInOutcome.Success);
        return new EnrollmentCompleted(started, [.. recovery.Select(code => code.Code)]);
    }

    private async Task<bool> UseSetupCodeAsync(Guid accountId, DateTimeOffset now, CancellationToken cancellationToken) =>
        await context.SetupCodes
            .Where(code => code.AccountId == accountId && code.UsedAt == null && code.ExpiresAt > now)
            .ExecuteUpdateAsync(code => code.SetProperty(row => row.UsedAt, now), cancellationToken) == 1;
}

internal sealed class CompleteEnrollmentEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapPost($"{area.Path}/enrollment",
                async (CompleteEnrollmentCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Area = area }, cancellationToken)).ToHttpResult(completed =>
                    {
                        SessionCookie.Write(context.Response, area.Audience, completed.Session.Token);
                        return TypedResults.Ok(new EnrollmentCompletedResponse(
                            SessionClaims.Name(completed.Session.Stage), completed.RecoveryCodes));
                    }))
            .RequireAuthorization(AuthenticationSetup.MayEnroll)
            .AsSecretCheck()
            .Produces<EnrollmentCompletedResponse>()
            .WithName($"{area.NamePrefix}CompleteEnrollment")
            .WithTags(area.Tag);
}
