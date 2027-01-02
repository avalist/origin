using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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

namespace Origin.Modules.Identity.Features.GetConsumerSession;

internal sealed record ConsumerSessionResponse(string? Email, bool IsFresh, DateTimeOffset FreshUntil)
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(ConsumerSessionResponse);
}

internal sealed record GetConsumerSessionQuery : IQuery<Result<ConsumerSessionResponse>>;

internal sealed class GetConsumerSessionQueryHandler(IdentityDbContext context, ConsumerSessions sessions, TimeProvider time)
    : IQueryHandler<GetConsumerSessionQuery, Result<ConsumerSessionResponse>>
{
    public async Task<Result<ConsumerSessionResponse>> Handle(GetConsumerSessionQuery request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        var consumer = await context.Consumers.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == session.ConsumerId, cancellationToken);
        // Deleted since the session was read.
        if (consumer is null)
            return SignInError.SessionEnded();

        return new ConsumerSessionResponse(consumer.Email, session.IsFresh(time.GetUtcNow()), session.FreshUntil);
    }
}

internal sealed class GetConsumerSessionEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{ConsumerEndpoints.Path}/session", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetConsumerSessionQuery(), cancellationToken))
                    .ToHttpResult(session => TypedResults.Ok(session)))
            .RequireConsumer()
            // Asking whether the session is alive must not keep it alive.
            .WithMetadata(new NotActivityAttribute())
            .Produces<ConsumerSessionResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized)
            .WithName("GetConsumerSession")
            .WithTags(ConsumerEndpoints.Tag);
}
