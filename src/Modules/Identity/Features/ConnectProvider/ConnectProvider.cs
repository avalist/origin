using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.ConnectProvider;

internal sealed record ConnectProviderCommand : ICommand<Result>;

/// <summary>Connects the provider with which this browser came back to the account that is signed in.</summary>
internal sealed class ConnectProviderCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, PendingProviders pendings, IActivityGate activities, TimeProvider time)
    : ICommandHandler<ConnectProviderCommand, Result>
{
    public async Task<Result> Handle(ConnectProviderCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        var now = time.GetUtcNow();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockFreshConsumerAsync(session, now, cancellationToken);
        if (locked.IsFailure)
            return locked;
        if (pendings.Find() is not { } account)
            return Result.Failure(ConsumerError.ProviderAttemptEnded());

        var connected = await context.ConsumerLogins
            .Where(row => row.ConsumerId == session.ConsumerId && row.Provider == account.Provider)
            .Select(row => row.Subject).SingleOrDefaultAsync(cancellationToken);
        // The button was pressed twice.
        if (connected == account.Subject)
            return Result.Success();
        if (connected is not null)
            return Result.Failure(ConsumerError.ProviderAlreadyConnected());

        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed;
        if (!await context.AddLoginAsync(session.ConsumerId, account, now, cancellationToken))
            return Result.Failure(ConsumerError.ProviderTaken());

        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ConnectProviderEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/providers",
                async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(new ConnectProviderCommand(), cancellationToken)).ToHttpResult(() =>
                    {
                        ConsumerCookie.Provider.Delete(context.Response);
                        return TypedResults.NoContent();
                    }))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .WithName("ConnectConsumerProvider")
            .WithTags(ConsumerEndpoints.Tag);
}
