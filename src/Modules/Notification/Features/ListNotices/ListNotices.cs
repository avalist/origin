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
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.ListNotices;

internal sealed record ListNoticesQuery(string? Cursor, int? Limit) : IQuery<Result<NoticePage>>;

/// <summary>
/// Title and body are Thai text. A blank line separates paragraphs. <c>BrandId</c> is the brand to review, or null if
/// the notice asks for no review. <c>ProductId</c> is its product to review, or null if the review is not about one.
/// <c>Activity</c> is the code of the activity, such as <c>campaigns</c> for a campaign to review. <c>Template</c> is the kind
/// of notice, such as <c>campaign_outdated</c> for a campaign that needs another approval.
/// </summary>
internal sealed record NoticeResponse(
    Guid Id, string Title, string Body, string Activity, string Template, Guid? BrandId, Guid? ProductId,
    DateTimeOffset OccurredAt, DateTimeOffset? ReadAt);

internal sealed record NoticePage(IReadOnlyList<NoticeResponse> Items, string? NextCursor);

internal sealed class ListNoticesValidator : AbstractValidator<ListNoticesQuery>
{
    public ListNoticesValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 notices.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListNoticesQueryHandler(NotificationDbContext context, IActorContext actor, NoticeTemplates templates)
    : IQueryHandler<ListNoticesQuery, Result<NoticePage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<NoticePage>> Handle(ListNoticesQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var accountId = actor.AccountId!.Value;
        var notices = context.Notices.AsNoTracking().Where(row => row.AccountId == accountId);
        if (request.Cursor is { } value && PageCursor.TryRead(value, out var cursor))
        {
            notices = notices.Where(row => row.OccurredAt < cursor.OccurredAt
                || (row.OccurredAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }

        // One more than asked for shows whether another page exists.
        var found = await notices.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id).Take(limit + 1)
            .ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        var next = found.Count > limit ? new PageCursor(page[^1].OccurredAt, page[^1].Id).Write() : null;
        return new NoticePage([.. page.Select(ToResponse)], next);
    }

    private NoticeResponse ToResponse(Notice notice)
    {
        var text = templates.Write(notice);
        return new NoticeResponse(
            notice.Id, text.Title, string.Join("\n\n", text.Paragraphs), notice.Activity, notice.TemplateKey,
            notice.BrandId, notice.ProductId, notice.OccurredAt, notice.ReadAt);
    }
}

internal sealed class ListNoticesEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/admin/notices",
                async ([AsParameters] ListNoticesQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.NoticeRead)
            .Produces<NoticePage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListNotices")
            .WithTags("Admin");
}
