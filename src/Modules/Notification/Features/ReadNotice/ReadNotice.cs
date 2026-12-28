using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.ReadNotice;

internal sealed record ReadNoticeCommand(Guid Id) : ICommand<Result>;

internal sealed class ReadNoticeCommandHandler(NotificationDbContext context, IActorContext actor, TimeProvider time)
    : ICommandHandler<ReadNoticeCommand, Result>
{
    public async Task<Result> Handle(ReadNoticeCommand request, CancellationToken cancellationToken)
    {
        var accountId = actor.AccountId!.Value;
        var now = time.GetUtcNow();
        // Reading again keeps the first time. A notice of someone else looks like one that does not exist.
        var found = await context.Notices.Where(row => row.Id == request.Id && row.AccountId == accountId)
            .ExecuteUpdateAsync(notice => notice.SetProperty(row => row.ReadAt, row => row.ReadAt ?? now), cancellationToken);
        return found == 0 ? Error.NotFound("not_found", "The notice does not exist") : Result.Success();
    }
}

internal sealed class ReadNoticeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/admin/notices/{id:guid}/read",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ReadNoticeCommand(id), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.NoticeRead)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("ReadNotice")
            .WithTags("Admin");
}
