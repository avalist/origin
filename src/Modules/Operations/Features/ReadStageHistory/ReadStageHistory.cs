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
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Features.Shared;
using Origin.Modules.Operations.Infrastructure.Persistence;

namespace Origin.Modules.Operations.Features.ReadStageHistory;

/// <summary>Newest first. Without a brand it covers the whole activity and all of its brands.</summary>
internal sealed record ReadStageHistoryQuery(string Activity, Guid? BrandId, string? Cursor, int? Limit)
    : IQuery<Result<StageHistoryPage>>, IStageRequest;

/// <summary><c>Change</c> is <c>approved</c>, <c>paused</c>, <c>reopened</c> or <c>revoked</c>.</summary>
internal sealed record StageHistoryResponse(
    Guid Id, DateTimeOffset OccurredAt, Guid OperatorId, string Change, Guid? BrandId, int Version, string? Reason,
    string? AlternateChannel, string? Environment, string? RecoveryPeriod, IReadOnlyList<string>? Gates,
    string? PolicyVersion, string? FounderName, DateOnly? AuthorizedOn, string? EvidenceReference, DateOnly? EndsOn);

internal sealed record StageHistoryPage(IReadOnlyList<StageHistoryResponse> Items, string? NextCursor);

internal sealed class ReadStageHistoryValidator : AbstractValidator<ReadStageHistoryQuery>
{
    public ReadStageHistoryValidator()
    {
        this.CheckScope();
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 changes.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ReadStageHistoryQueryHandler(OperationsDbContext context)
    : IQueryHandler<ReadStageHistoryQuery, Result<StageHistoryPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<StageHistoryPage>> Handle(ReadStageHistoryQuery request, CancellationToken cancellationToken)
    {
        if (Activity.Find(request.Activity) is not { } activity)
            return StageError.Unknown();

        var limit = request.Limit ?? DefaultLimit;
        var changes = context.StageHistory.AsNoTracking().Where(row => row.Activity == activity.Code);
        if (request.BrandId is { } brandId)
            changes = changes.Where(row => row.BrandId == brandId);
        if (request.Cursor is { } value && PageCursor.TryRead(value, out var cursor))
        {
            changes = changes.Where(row => row.OccurredAt < cursor.OccurredAt
                || (row.OccurredAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }

        // One more than asked for shows whether another page exists.
        var found = await changes.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id)
            .Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        var next = found.Count > limit ? new PageCursor(page[^1].OccurredAt, page[^1].Id).Write() : null;
        return new StageHistoryPage([.. page.Select(ToResponse)], next);
    }

    private static StageHistoryResponse ToResponse(StageHistory row) => new(
        row.Id, row.OccurredAt, row.OperatorId, row.Change, row.BrandId, row.Version, row.Reason, row.AlternateChannel,
        row.Environment, row.RecoveryPeriod, row.Gates, row.PolicyVersion, row.FounderName, row.AuthorizedOn,
        row.EvidenceReference, row.EndsOn);
}

internal sealed class ReadStageHistoryEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{StageEndpoints.Path}/{{activity}}/history",
                async ([AsParameters] ReadStageHistoryQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.StageRead)
            .Produces<StageHistoryPage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound)
            .WithName("ReadStageHistory")
            .WithTags("Admin");
}
