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
        var (items, next) = await UpdatePages.ReadAsync(context, reader, request.BrandId, request.Before, cancellationToken);
        return new UpdatesResponse(items, next);
    }
}

internal sealed class ListOwnUpdatesHandler(
    EngagementDbContext context, UpdateReader reader, IBrandContext caller, TimeProvider time)
    : IQueryHandler<ListOwnUpdatesQuery, Result<OwnUpdatesResponse>>
{
    public async Task<Result<OwnUpdatesResponse>> Handle(ListOwnUpdatesQuery request, CancellationToken cancellationToken)
    {
        var (items, next) = await UpdatePages.ReadAsync(context, reader, caller.BrandId, request.Before, cancellationToken);
        var written = await context.CountUpdatesOfDayAsync(caller.BrandId, time.GetUtcNow(), cancellationToken);
        return new OwnUpdatesResponse(items, next, Math.Max(0, BrandUpdate.DailyLimit - written));
    }
}

internal static class UpdatePages
{
    private const int Size = 20;

    public static async Task<(IReadOnlyList<UpdateResponse> Items, string? Next)> ReadAsync(EngagementDbContext context,
        UpdateReader reader, Guid brandId, string? before, CancellationToken cancellationToken)
    {
        var updates = context.ExistingUpdates(brandId);
        if (before is not null && PageCursor.TryRead(before, out var cursor))
        {
            updates = updates.Where(row => row.PublishedAt < cursor.OccurredAt
                || (row.PublishedAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }

        // One more than the page holds shows whether there are older ones.
        var found = await updates.OrderByDescending(row => row.PublishedAt).ThenByDescending(row => row.Id)
            .Take(Size + 1).ToListAsync(cancellationToken);
        var page = found.Take(Size).ToList();
        return (await reader.DescribeAsync(brandId, page, cancellationToken),
            found.Count > Size ? new PageCursor(page[^1].PublishedAt, page[^1].Id).Write() : null);
    }

    public static void Cursor<T>(this IRuleBuilder<T, string?> rule) =>
        rule.Must(before => before is null || PageCursor.TryRead(before, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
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
