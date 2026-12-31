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

/// <summary><c>Filter</c> is one of <see cref="ListingFilters"/>, or null for what is in review.</summary>
internal sealed record ListListingsQuery(string? Filter, string? Cursor, int? Limit) : IQuery<Result<ListingPage>>;

internal static class ListingFilters
{
    /// <summary>What an operator must decide. Oldest first.</summary>
    public const string Review = RevisionStatus.Review;

    /// <summary>
    /// What an operator can put into review. Newest first. Also products of a brand that is not approved now, because
    /// only the Seller module knows that.
    /// </summary>
    public const string Published = RevisionStatus.Published;

    public static IReadOnlyList<string> All { get; } = [Review, Published];
}

/// <summary>
/// One version. <c>BrandName</c> is the one at that time. <c>At</c> is when the brand published it, which orders
/// the list. <c>ReviewAt</c> and <c>ReviewCause</c> are those of its latest review.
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
    public required string? ReviewCause { get; init; }
    public required DateTimeOffset? ReviewAt { get; init; }
}

internal sealed record ListingPage(IReadOnlyList<ListingItemResponse> Items, string? NextCursor);

internal sealed class ListListingsValidator : AbstractValidator<ListListingsQuery>
{
    public ListListingsValidator()
    {
        RuleFor(query => query.Filter)
            .Must(value => value is null || ListingFilters.All.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("filter_invalid").WithMessage("Choose review or published.");
        RuleFor(query => query.Limit).InclusiveBetween(1, 100)
            .WithErrorCode("limit_invalid").WithMessage("Ask for 1 to 100 listings.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListListingsHandler(CatalogueDbContext context)
    : IQueryHandler<ListListingsQuery, Result<ListingPage>>
{
    private const int DefaultLimit = 50;

    public async Task<Result<ListingPage>> Handle(ListListingsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var status = request.Filter ?? ListingFilters.Review;
        var listings = context.ListingRevisions.Where(row => row.Status == status);
        PageCursor? after = request.Cursor is { } value && PageCursor.TryRead(value, out var cursor) ? cursor : null;
        listings = status == ListingFilters.Review ? OldestFirst(listings, after) : NewestFirst(listings, after);

        // One more than asked for shows whether another page exists.
        var found = await listings.Take(limit + 1).Select(row => new ListingItemResponse
        {
            Id = row.Id, BrandId = row.BrandId, ProductId = row.ProductId, Number = row.Number, BrandName = row.BrandName,
            Title = row.Title, Category = row.Category, At = row.SubmittedAt, ReviewCause = row.ReviewCause,
            ReviewAt = row.ReviewAt
        }).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        return new ListingPage(
            page, found.Count > limit ? new PageCursor(page[^1].At, page[^1].Id).Write() : null);
    }

    private static IQueryable<ListingRevision> OldestFirst(IQueryable<ListingRevision> listings, PageCursor? after)
    {
        if (after is { } cursor)
        {
            listings = listings.Where(row => row.SubmittedAt > cursor.OccurredAt
                || (row.SubmittedAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) > 0));
        }
        return listings.OrderBy(row => row.SubmittedAt).ThenBy(row => row.Id);
    }

    private static IQueryable<ListingRevision> NewestFirst(IQueryable<ListingRevision> listings, PageCursor? after)
    {
        if (after is { } cursor)
        {
            listings = listings.Where(row => row.SubmittedAt < cursor.OccurredAt
                || (row.SubmittedAt == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) < 0));
        }
        return listings.OrderByDescending(row => row.SubmittedAt).ThenByDescending(row => row.Id);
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
