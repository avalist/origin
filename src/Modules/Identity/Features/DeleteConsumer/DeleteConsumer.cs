using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.DeleteConsumer;

internal sealed record DeleteConsumerCommand : ICommand<Result>;

/// <summary>
/// Deletes the account with everything that leads to the person, at once and for good. Other modules follow. It works
/// also while no account can be opened.
/// </summary>
internal sealed class DeleteConsumerCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, RecoverySettings recovery, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<DeleteConsumerCommand, Result>
{
    /// <summary>Lets requests end that were already counting something for this account.</summary>
    private static readonly TimeSpan OpenRequests = TimeSpan.FromSeconds(10);

    public async Task<Result> Handle(DeleteConsumerCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        var now = time.GetUtcNow();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockFreshConsumerAsync(session, now, cancellationToken);
        if (locked.IsFailure)
            return locked;

        var consumer = context.Consumers.Where(row => row.Id == session.ConsumerId);
        if (await consumer.Select(row => row.Email).SingleAsync(cancellationToken) is { } email)
        {
            context.AddNotice(ConsumerNotice.AccountDeleted, email, recovery, time);
            // Codes for signing in name only the address.
            await context.ConsumerCodes.Where(row => row.Email == email).ExecuteDeleteAsync(cancellationToken);
        }

        // Its sessions, providers and codes go with it.
        await consumer.ExecuteDeleteAsync(cancellationToken);
        context.AppendEvent(new ConsumerDeleted(session.ConsumerId), recovery, time, now + OpenRequests);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.Deleted);
        return Result.Success();
    }
}

internal sealed class DeleteConsumerEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete($"{ConsumerEndpoints.Path}/account",
                async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(new DeleteConsumerCommand(), cancellationToken)).ToHttpResult(() =>
                    {
                        ConsumerCookie.Session.Delete(context.Response);
                        ConsumerCookie.Code.Delete(context.Response);
                        ConsumerCookie.Provider.Delete(context.Response);
                        return TypedResults.NoContent();
                    }))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("DeleteConsumer")
            .WithTags(ConsumerEndpoints.Tag);
}
