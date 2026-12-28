using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.PrepareEnrollment;

internal sealed record EnrollmentResponse(string Secret, string Uri, bool NeedsPassword);

/// <summary>A command although it answers a GET: the first call creates the secret that the session keeps.</summary>
internal sealed record PrepareEnrollmentCommand : ICommand<Result<EnrollmentResponse>>;

internal sealed class PrepareEnrollmentCommandHandler(
    IdentityDbContext context, UserManager<Account> accounts, PendingSecrets secrets, IActorContext actor)
    : ICommandHandler<PrepareEnrollmentCommand, Result<EnrollmentResponse>>
{
    private const string Issuer = "Coffee Collective";

    public async Task<Result<EnrollmentResponse>> Handle(
        PrepareEnrollmentCommand request, CancellationToken cancellationToken)
    {
        var sessions = context.Sessions.AsNoTracking().Where(session => session.Id == actor.SessionId);
        var fresh = secrets.Protect(accounts.GenerateNewAuthenticatorKey());
        // Of two first calls, one wins and both read its secret.
        await context.Sessions.Where(session => session.Id == actor.SessionId && session.PendingAuthenticatorSecret == null)
            .ExecuteUpdateAsync(session => session.SetProperty(row => row.PendingAuthenticatorSecret, fresh), cancellationToken);

        var session = await sessions.SingleAsync(cancellationToken);
        var secret = secrets.Unprotect(session.PendingAuthenticatorSecret!);
        var email = await context.Users.Where(user => user.Id == session.AccountId)
            .Select(user => user.Email!).SingleAsync(cancellationToken);
        var uri = $"otpauth://totp/{Uri.EscapeDataString(Issuer)}:{Uri.EscapeDataString(email)}" +
            $"?secret={secret}&issuer={Uri.EscapeDataString(Issuer)}&digits=6&period=30";
        return new EnrollmentResponse(secret, uri, session.Stage == SessionStage.Setup);
    }
}

internal sealed class PrepareEnrollmentEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapGet($"{area.Path}/enrollment",
                async (ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new PrepareEnrollmentCommand(), cancellationToken))
                        .ToHttpResult(enrollment => TypedResults.Ok(enrollment)))
            .RequireAuthorization(AuthenticationSetup.MayEnroll)
            .Produces<EnrollmentResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName($"{area.NamePrefix}GetEnrollment")
            .WithTags(area.Tag);
}
