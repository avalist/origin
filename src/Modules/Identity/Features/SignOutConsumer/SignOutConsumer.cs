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

namespace Origin.Modules.Identity.Features.SignOutConsumer;

internal sealed record SignOutConsumerCommand(bool Everywhere) : ICommand<Result>;

internal sealed class SignOutConsumerCommandHandler(IdentityDbContext context, ConsumerSessions sessions)
    : ICommandHandler<SignOutConsumerCommand, Result>
{
    public async Task<Result> Handle(SignOutConsumerCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // A sign-in that is being saved ends first, so that signing out everywhere ends its session too.
        await context.LockConsumerAsync(session.ConsumerId, cancellationToken);
        await context.ConsumerSessions
            .Where(row => request.Everywhere ? row.ConsumerId == session.ConsumerId : row.Id == session.Id)
            .ExecuteDeleteAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SignOutConsumerEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        Map(endpoints, "sign-out", "SignOutConsumer", everywhere: false);
        Map(endpoints, "sign-out-everywhere", "SignOutConsumerEverywhere", everywhere: true);
    }

    private static void Map(IEndpointRouteBuilder endpoints, string path, string name, bool everywhere) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/{path}",
                async (ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(new SignOutConsumerCommand(everywhere), cancellationToken)).ToHttpResult(() =>
                    {
                        ConsumerCookie.Session.Delete(context.Response);
                        return TypedResults.NoContent();
                    }))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName(name)
            .WithTags(ConsumerEndpoints.Tag);
}
