using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.DeleteUpdate;

/// <summary>It cannot be undone. It also works while the brand may not write.</summary>
internal sealed record DeleteUpdateCommand(Guid Id) : ICommand<Result>;

internal sealed class DeleteUpdateHandler(EngagementDbContext context, UpdateAccess access, TimeProvider time)
    : ICommandHandler<DeleteUpdateCommand, Result>
{
    public async Task<Result> Handle(DeleteUpdateCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Locked, so that an edit at the same moment cannot make the deletion fail.
        if (await context.Updates.FromSql($"""
                SELECT * FROM engagement.updates
                WHERE brand_id = {access.BrandId} AND id = {request.Id} AND deleted_at IS NULL FOR NO KEY UPDATE
                """).SingleOrDefaultAsync(cancellationToken) is not { } update)
            return EngagementError.UpdateUnknown();
        update.Delete(time.GetUtcNow());
        access.Audit("update.deleted", update);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class DeleteUpdateEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapDelete($"{UpdateAccess.Path}/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new DeleteUpdateCommand(id), cancellationToken)).ToHttpResult(TypedResults.NoContent))
            .RequireBrandRight(BrandRights.StorefrontManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("DeleteUpdate")
            .WithTags("Brand");
}
