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

/// <param name="Providers">The connected providers.</param>
/// <param name="EmailCodes">Whether codes by email are on. Otherwise the email cannot be changed, and is no way to sign in.</param>
internal sealed record ConsumerSessionResponse(
    string? Email, IReadOnlyList<string> Providers, bool EmailCodes, bool IsFresh, DateTimeOffset FreshUntil)
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(ConsumerSessionResponse);
}

internal sealed record GetConsumerSessionQuery : IQuery<Result<ConsumerSessionResponse>>;

internal sealed class GetConsumerSessionQueryHandler(
    IdentityDbContext context, ConsumerSessions sessions, ConsumerEmailCodes emailCodes, TimeProvider time)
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

        var connected = await context.ConsumerLogins.Where(row => row.ConsumerId == consumer.Id)
            .Select(row => row.Provider).ToListAsync(cancellationToken);
        return new ConsumerSessionResponse(consumer.Email, [.. ConsumerProvider.All.Where(connected.Contains)],
            emailCodes.Enabled, session.IsFresh(time.GetUtcNow()), session.FreshUntil);
    }
}

internal sealed class GetConsumerSessionEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{ConsumerEndpoints.Path}/session", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new GetConsumerSessionQuery(), cancellationToken))
                    .ToHttpResult(session => TypedResults.Ok(session)))
            .RequireConsumer()
            .Produces<ConsumerSessionResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized)
            .WithName("GetConsumerSession")
            .WithTags(ConsumerEndpoints.Tag);
}
