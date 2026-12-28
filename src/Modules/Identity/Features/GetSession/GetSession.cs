using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.GetSession;

internal sealed record SessionResponse(string Stage, string Email, DateTimeOffset ExpiresAt);

internal sealed record GetSessionQuery : IQuery<Result<SessionResponse>>;

internal sealed class GetSessionQueryHandler(IdentityDbContext context, IActorContext actor)
    : IQueryHandler<GetSessionQuery, Result<SessionResponse>>
{
    public async Task<Result<SessionResponse>> Handle(GetSessionQuery request, CancellationToken cancellationToken)
    {
        var session = await context.Sessions.AsNoTracking()
            .SingleAsync(row => row.Id == actor.SessionId, cancellationToken);
        var account = context.Users.Where(user => user.Id == session.AccountId);
        var email = await account.Select(user => user.Email!).SingleAsync(cancellationToken);
        return new SessionResponse(SessionClaims.Name(session.Stage), email, session.EndsAt);
    }
}

internal sealed class GetSessionEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapGet($"{area.Path}/session", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetSessionQuery(), cancellationToken))
                    .ToHttpResult(session => TypedResults.Ok(session)))
            .RequireAuthorization(AuthenticationSetup.AnySession)
            // Asking whether the session is alive must not keep it alive.
            .WithMetadata(new NotActivityAttribute())
            .Produces<SessionResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized)
            .WithName($"{area.NamePrefix}GetSession")
            .WithTags(area.Tag);
}
