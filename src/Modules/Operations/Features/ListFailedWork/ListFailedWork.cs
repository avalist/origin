using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Operations.Features.ListFailedWork;

internal sealed record ListFailedWorkQuery(string? Cursor, int? Limit) : IQuery<Result<FailedWorkPage>>;

/// <summary><c>State</c> is <c>failed</c>, or <c>quarantined</c> for an item from another recovery period.</summary>
internal sealed record FailedWorkResponse(
    string Module, Guid Id, string Type, string State, DateTimeOffset OccurredAt, DateTimeOffset? FailedAt, int Attempts,
    string? ErrorCode);

internal sealed record FailedWorkPage(IReadOnlyList<FailedWorkResponse> Items, string? NextCursor);

internal sealed class ListFailedWorkValidator : AbstractValidator<ListFailedWorkQuery>
{
    public ListFailedWorkValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 items.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListFailedWorkQueryHandler(IOutboxAdministration outbox)
    : IQueryHandler<ListFailedWorkQuery, Result<FailedWorkPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<FailedWorkPage>> Handle(ListFailedWorkQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        PageCursor? after = request.Cursor is { } value && PageCursor.TryRead(value, out var cursor) ? cursor : null;
        // One more than asked for shows whether another page exists.
        var found = await outbox.ListAsync(after, limit + 1, cancellationToken);
        var page = found.Take(limit).ToList();
        var next = found.Count > limit ? new PageCursor(page[^1].OccurredAt, page[^1].Id).Write() : null;
        return new FailedWorkPage([.. page.Select(ToResponse)], next);
    }

    private static FailedWorkResponse ToResponse(FailedWorkItem item) => new(
        item.Module, item.Id, item.Type, item.FailedAt is null ? "quarantined" : "failed", item.OccurredAt, item.FailedAt,
        item.Attempts, item.ErrorCode);
}

internal sealed class ListFailedWorkEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/admin/failed-work",
                async ([AsParameters] ListFailedWorkQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.WorkRead)
            .Produces<FailedWorkPage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListFailedWork")
            .WithTags("Admin");
}
