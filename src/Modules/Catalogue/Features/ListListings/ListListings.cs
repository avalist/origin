using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ListListings;

/// <summary><c>Filter</c> is one of <see cref="ListingFilters"/>, or null for what waits for a decision.</summary>
internal sealed record ListListingsQuery(string? Filter, string? Cursor, int? Limit) : IQuery<Result<ListingPage>>;

internal static class ListingFilters
{
    /// <summary>What waits for a decision. <c>At</c> is when it was submitted.</summary>
    public const string Waiting = "waiting";

    /// <summary>
    /// Approvals that end within 30 days. <c>At</c> is when they end. Also those of a brand that is not approved now,
    /// because only the Seller module knows that.
    /// </summary>
    public const string Ending = "ending";

    public static IReadOnlyList<string> All { get; } = [Waiting, Ending];
}

/// <summary>
/// One version. <c>BrandName</c> is the one at submission. <c>At</c> depends on the filter: since when it waits, or when
/// its approval ends.
/// </summary>
internal sealed record ListingItemResponse
{
    public required Guid Id { get; init; }
    public required Guid BrandId { get; init; }
    public required Guid ProductId { get; init; }
    public required int Number { get; init; }
    public required string BrandName { get; init; }
    public required string Title { get; init; }
    public required string Category { get; init; }
    public required DateTimeOffset At { get; init; }
}

/// <summary>Oldest first.</summary>
internal sealed record ListingPage(IReadOnlyList<ListingItemResponse> Items, string? NextCursor);

internal sealed class ListListingsValidator : AbstractValidator<ListListingsQuery>
{
    public ListListingsValidator()
    {
        RuleFor(query => query.Filter)
            .Must(value => value is null || ListingFilters.All.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("filter_invalid").WithMessage("Choose waiting or ending.");
        RuleFor(query => query.Limit).InclusiveBetween(1, 100)
            .WithErrorCode("limit_invalid").WithMessage("Ask for 1 to 100 listings.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListListingsHandler(CatalogueDbContext context, TimeProvider time)
    : IQueryHandler<ListListingsQuery, Result<ListingPage>>
{
    private const int DefaultLimit = 50;
    private const int EndingDays = 30;

    public async Task<Result<ListingPage>> Handle(ListListingsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var listings = request.Filter == ListingFilters.Ending ? Ending() : Waiting();
        if (request.Cursor is { } value && PageCursor.TryRead(value, out var cursor))
        {
            listings = listings.Where(row => row.At > cursor.OccurredAt
                || (row.At == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) > 0));
        }

        // One more than asked for shows whether another page exists.
        var found = await listings.OrderBy(row => row.At).ThenBy(row => row.Id).Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        return new ListingPage(page, found.Count > limit ? new PageCursor(page[^1].At, page[^1].Id).Write() : null);
    }

    private IQueryable<ListingItemResponse> Waiting() =>
        from revision in context.ListingRevisions
        where revision.Status == RevisionStatus.Submitted
        select new ListingItemResponse
        {
            Id = revision.Id, BrandId = revision.BrandId, ProductId = revision.ProductId, Number = revision.Number,
            BrandName = revision.BrandName, Title = revision.Title, Category = revision.Category, At = revision.SubmittedAt
        };

    private IQueryable<ListingItemResponse> Ending()
    {
        var now = time.GetUtcNow();
        var soon = now.AddDays(EndingDays);
        return
            from revision in context.ListingRevisions
            let approval = revision.Approval
            where approval != null && approval.EndedAt == null && approval.ValidUntil > now && approval.ValidUntil <= soon
            select new ListingItemResponse
            {
                Id = revision.Id, BrandId = revision.BrandId, ProductId = revision.ProductId, Number = revision.Number,
                BrandName = revision.BrandName, Title = revision.Title, Category = revision.Category, At = approval.ValidUntil
            };
    }
}

internal static class ListListingsEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/listings",
                async ([AsParameters] ListListingsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequirePermission(Permissions.ListingRead)
            .Produces<ListingPage>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListListings")
            .WithTags("Admin");
}
