using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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

namespace Origin.Modules.Identity.Features.SignOut;

internal sealed record SignOutCommand(AuthArea Area) : ICommand<Result>;

internal sealed class SignOutCommandHandler(IdentityDbContext context, IActorContext actor, TimeProvider time)
    : ICommandHandler<SignOutCommand, Result>
{
    public async Task<Result> Handle(SignOutCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var session = await context.Sessions.AsNoTracking()
            .SingleAsync(row => row.Id == actor.SessionId, cancellationToken);
        if (await context.EndSessionAsync(session.Id, time, cancellationToken) && session.Stage == SessionStage.Active)
        {
            context.AuditAccount(request.Area, request.Area.SignedOut, session.AccountId, time);
            await context.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SignOutEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapPost($"{area.Path}/sign-out",
                async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(new SignOutCommand(area), cancellationToken)).ToHttpResult(() =>
                    {
                        SessionCookie.Delete(context.Response, area.Audience);
                        return TypedResults.NoContent();
                    }))
            .RequireAuthorization(AuthenticationSetup.AnySession)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName($"{area.NamePrefix}SignOut")
            .WithTags(area.Tag);
}
