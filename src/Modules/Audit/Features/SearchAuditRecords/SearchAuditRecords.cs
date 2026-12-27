using System.Buffers.Text;
using System.Globalization;
using System.Text;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Audit.Infrastructure.Persistence;

namespace Origin.Modules.Audit.Features.SearchAuditRecords;

/// <summary>Newest first. Every filter is optional, and <c>cursor</c> continues from an earlier page.</summary>
internal sealed record SearchAuditRecordsQuery : IQuery<Result<AuditRecordPage>>
{
    public string? Action { get; init; }
    public string? ActorId { get; init; }
    public string? TargetType { get; init; }
    public string? TargetId { get; init; }
    public string? Outcome { get; init; }
    public DateTimeOffset? From { get; init; }
    public DateTimeOffset? To { get; init; }
    public string? Cursor { get; init; }
    public int? Limit { get; init; }
}

internal sealed record AuditRecordResponse(
    Guid Id, DateTimeOffset OccurredAt, string ActorType, string ActorId, string Action, string TargetType,
    string? TargetId, string? ScopeType, string? ScopeId, string Outcome, string? Reason, JsonElement? Changes,
    string TraceId);

internal sealed record AuditRecordPage(IReadOnlyList<AuditRecordResponse> Items, string? NextCursor);

internal sealed class SearchAuditRecordsValidator : AbstractValidator<SearchAuditRecordsQuery>
{
    public SearchAuditRecordsValidator()
    {
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 records.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || AuditCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

/// <summary>The position after the last record of a page. It holds nothing that the page did not show.</summary>
internal readonly record struct AuditCursor(DateTimeOffset OccurredAt, Guid Id)
{
    public string Write() => Base64Url.EncodeToString(
        Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{OccurredAt.UtcTicks}|{Id:N}")));

    public static bool TryRead(string value, out AuditCursor cursor)
    {
        cursor = default;
        if (value.Length > 128 || !Base64Url.IsValid(value))
            return false;

        var parts = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(value)).Split('|');
        if (parts.Length != 2 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            || ticks > DateTime.MaxValue.Ticks || !Guid.TryParseExact(parts[1], "N", out var id))
            return false;

        cursor = new AuditCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
        return true;
    }
}

/// <summary>A query that also appends: every read of the audit trail is itself recorded.</summary>
internal sealed class SearchAuditRecordsQueryHandler(AuditDbContext context, IActorContext actor, TimeProvider time)
    : IQueryHandler<SearchAuditRecordsQuery, Result<AuditRecordPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<AuditRecordPage>> Handle(
        SearchAuditRecordsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var records = Filter(context.Set<AuditRecord>().AsNoTracking(), request);
        // One more than asked for shows whether another page exists.
        var found = await records.OrderByDescending(row => row.OccurredAt).ThenByDescending(row => row.Id)
            .Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();

        context.AppendAudit(
            new AuditEntry(AuditActions.AuditRead, new AuditActor("operator", actor.AccountId!.Value.ToString()),
                new AuditTarget("audit_records"), AuditOutcome.Success),
            time);
        await context.SaveChangesAsync(cancellationToken);

        var next = found.Count > limit ? new AuditCursor(page[^1].OccurredAt, page[^1].Id).Write() : null;
        return new AuditRecordPage([.. page.Select(ToResponse)], next);
    }

    private static IQueryable<AuditRecord> Filter(IQueryable<AuditRecord> records, SearchAuditRecordsQuery request)
    {
        if (request.Action is { } action)
            records = records.Where(row => row.Action == action);
        if (request.ActorId is { } actorId)
            records = records.Where(row => row.ActorId == actorId);
        if (request.TargetType is { } targetType)
            records = records.Where(row => row.TargetType == targetType);
        if (request.TargetId is { } targetId)
            records = records.Where(row => row.TargetId == targetId);
        if (request.Outcome is { } outcome)
            records = records.Where(row => row.Outcome == outcome);
        if (request.From?.ToUniversalTime() is { } from)
            records = records.Where(row => row.OccurredAt >= from);
        if (request.To?.ToUniversalTime() is { } to)
            records = records.Where(row => row.OccurredAt < to);
        if (request.Cursor is { } value && AuditCursor.TryRead(value, out var cursor))
        {
            records = records.Where(row => row.OccurredAt < cursor.OccurredAt
                || (row.OccurredAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }

        return records;
    }

    private static AuditRecordResponse ToResponse(AuditRecord row) => new(
        row.Id, row.OccurredAt, row.ActorType, row.ActorId, row.Action, row.TargetType, row.TargetId, row.ScopeType,
        row.ScopeId, row.Outcome, row.Reason,
        row.Changes is null ? null : JsonElement.Parse(row.Changes), row.TraceId);
}

internal sealed class SearchAuditRecordsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/admin/audit-records",
                async ([AsParameters] SearchAuditRecordsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.AuditRead)
            .Produces<AuditRecordPage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("SearchAuditRecords")
            .WithTags("Admin");
}
