using FluentValidation;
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

namespace Origin.Modules.Engagement.Features.ListUpdates;

/// <summary>The updates of a brand that are not deleted, the latest first, for operators.</summary>
internal sealed record ListUpdatesQuery(Guid BrandId, string? Before) : IQuery<Result<UpdatesResponse>>;

/// <param name="Items">Also those that an operator hides.</param>
/// <param name="Next">Send it as <c>before</c> for older ones. Null if there are none.</param>
internal sealed record UpdatesResponse(IReadOnlyList<UpdateResponse> Items, string? Next);

/// <summary>The same for the brand that wrote them.</summary>
internal sealed record ListOwnUpdatesQuery(string? Before) : IQuery<Result<OwnUpdatesResponse>>;

/// <param name="Items">Also those that an operator hides.</param>
/// <param name="Next">Send it as <c>before</c> for older ones. Null if there are none.</param>
/// <param name="LeftToday">How many new ones the brand can still write on this day in Bangkok.</param>
internal sealed record OwnUpdatesResponse(IReadOnlyList<UpdateResponse> Items, string? Next, int LeftToday);

internal sealed class ListUpdatesValidator : AbstractValidator<ListUpdatesQuery>
{
    public ListUpdatesValidator() => RuleFor(query => query.Before).Cursor();
}

internal sealed class ListOwnUpdatesValidator : AbstractValidator<ListOwnUpdatesQuery>
{
    public ListOwnUpdatesValidator() => RuleFor(query => query.Before).Cursor();
}

internal sealed class ListUpdatesHandler(EngagementDbContext context, UpdateReader reader)
    : IQueryHandler<ListUpdatesQuery, Result<UpdatesResponse>>
{
    public async Task<Result<UpdatesResponse>> Handle(ListUpdatesQuery request, CancellationToken cancellationToken)
    {
        var (items, next) = await BrandUpdatePages.ReadAsync(context, reader, request.BrandId, request.Before, cancellationToken);
        return new UpdatesResponse(items, next);
    }
}

internal sealed class ListOwnUpdatesHandler(
    EngagementDbContext context, UpdateReader reader, IBrandContext caller, TimeProvider time)
    : IQueryHandler<ListOwnUpdatesQuery, Result<OwnUpdatesResponse>>
{
    public async Task<Result<OwnUpdatesResponse>> Handle(ListOwnUpdatesQuery request, CancellationToken cancellationToken)
    {
        var (items, next) = await BrandUpdatePages.ReadAsync(context, reader, caller.BrandId, request.Before, cancellationToken);
        var written = await context.CountUpdatesOfDayAsync(caller.BrandId, time.GetUtcNow(), cancellationToken);
        return new OwnUpdatesResponse(items, next, Math.Max(0, BrandUpdate.DailyLimit - written));
    }
}

internal static class BrandUpdatePages
{
    public static async Task<(IReadOnlyList<UpdateResponse> Items, string? Next)> ReadAsync(EngagementDbContext context,
        UpdateReader reader, Guid brandId, string? before, CancellationToken cancellationToken)
    {
        var found = await context.ExistingUpdates(brandId).LatestBefore(UpdatePages.ReadCursor(before))
            .ToListAsync(cancellationToken);
        var page = found.Take(UpdatePages.Size).ToList();
        return (await reader.DescribeAsync(brandId, page, cancellationToken),
            found.Count > UpdatePages.Size ? new PageCursor(page[^1].PublishedAt, page[^1].Id).Write() : null);
    }
}

internal sealed class ListUpdatesEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(UpdateAccess.Path,
                async (string? before, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ListOwnUpdatesQuery(before), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequireBrandRight(BrandRights.StorefrontManage)
            .Produces<OwnUpdatesResponse>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListOwnUpdates")
            .WithTags("Brand");

        endpoints.MapGet("/admin/brands/{id:guid}/updates",
                async (Guid id, string? before, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ListUpdatesQuery(id, before), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequirePermission(Permissions.EnforcementManage)
            .Produces<UpdatesResponse>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListUpdates")
            .WithTags("Admin");
    }
}
