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

namespace Origin.Modules.Identity.Features.DisconnectProvider;

internal sealed record DisconnectProviderCommand(string Provider) : ICommand<Result>;

/// <summary>Works also while no account can be opened.</summary>
internal sealed class DisconnectProviderCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, ConsumerProviders providers, ConsumerEmailCodes emailCodes,
    TimeProvider time)
    : ICommandHandler<DisconnectProviderCommand, Result>
{
    public async Task<Result> Handle(DisconnectProviderCommand request, CancellationToken cancellationToken)
    {
        if (!providers.IsOffered(request.Provider))
            return Result.Failure(ConsumerError.ProviderUnknown());

        var session = await sessions.GetAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // The lock makes two removals run one after the other, so that the second sees what the first left.
        var locked = await context.LockFreshConsumerAsync(session, time.GetUtcNow(), cancellationToken);
        if (locked.IsFailure)
            return locked;

        var connected = await context.ConsumerLogins.Where(row => row.ConsumerId == session.ConsumerId)
            .Select(row => row.Provider).ToListAsync(cancellationToken);
        // Already disconnected, such as by pressing the button twice.
        if (!connected.Contains(request.Provider))
            return Result.Success();
        // An email is a way in only while codes can be sent to it.
        if (connected.Count == 1
            && !(emailCodes.Enabled && await context.Consumers.AnyAsync(row => row.Id == session.ConsumerId && row.Email != null, cancellationToken)))
            return Result.Failure(ConsumerError.LastWayIn());

        await context.ConsumerLogins
            .Where(row => row.ConsumerId == session.ConsumerId && row.Provider == request.Provider)
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class DisconnectProviderEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete($"{ConsumerEndpoints.Path}/providers/{{provider}}",
                async (string provider, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new DisconnectProviderCommand(provider), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DisconnectConsumerProvider")
            .WithTags(ConsumerEndpoints.Tag);
}
