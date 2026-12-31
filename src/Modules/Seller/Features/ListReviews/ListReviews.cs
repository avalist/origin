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
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ListReviews;

/// <summary><c>Filter</c> is one of <see cref="ReviewFilters"/>, or null for what waits for a decision.</summary>
internal sealed record ListReviewsQuery(string? Filter, string? Cursor, int? Limit) : IQuery<Result<ReviewPage>>;

internal static class ReviewFilters
{
    /// <summary>What waits for a decision. <c>At</c> is when it was submitted, or when a channel went to review.</summary>
    public const string Waiting = "waiting";

    /// <summary>
    /// Brands whose current owner has not accepted the current agreement. <c>At</c> is when that owner started.
    /// </summary>
    public const string AgreementMissing = "agreement_missing";

    /// <summary>Approvals that end within 30 days. <c>At</c> is when they end.</summary>
    public const string ApprovalEnding = "approval_ending";

    public static IReadOnlyList<string> All { get; } = [Waiting, AgreementMissing, ApprovalEnding];
}

/// <summary>
/// <c>Kind</c> is <c>submission</c>, <c>channel</c>, <c>agreement</c> or <c>approval</c>. <c>At</c> depends on the filter: since when it
/// waits, since when the owner is there, or when the approval ends.
/// </summary>
internal sealed record ReviewResponse
{
    public required Guid Id { get; init; }
    public required string Kind { get; init; }
    public required Guid BrandId { get; init; }
    public required string BrandName { get; init; }
    public required DateTimeOffset At { get; init; }
}

/// <summary>Oldest first.</summary>
internal sealed record ReviewPage(IReadOnlyList<ReviewResponse> Items, string? NextCursor);

internal sealed class ListReviewsValidator : AbstractValidator<ListReviewsQuery>
{
    public ListReviewsValidator()
    {
        RuleFor(query => query.Filter)
            .Must(value => value is null || ReviewFilters.All.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("filter_invalid").WithMessage("Choose waiting, agreement_missing or approval_ending.");
        RuleFor(query => query.Limit).InclusiveBetween(1, 100).WithMessage("Ask for 1 to 100 reviews.");
        RuleFor(query => query.Cursor).Must(cursor => cursor is null || PageCursor.TryRead(cursor, out _))
            .WithErrorCode("cursor_invalid").WithMessage("The cursor is not valid.");
    }
}

internal sealed class ListReviewsQueryHandler(SellerDbContext context, AgreementVersions agreements, TimeProvider time)
    : IQueryHandler<ListReviewsQuery, Result<ReviewPage>>
{
    private const int DefaultLimit = 50;
    private const int EndingDays = 30;

    public async Task<Result<ReviewPage>> Handle(ListReviewsQuery request, CancellationToken cancellationToken)
    {
        var limit = request.Limit ?? DefaultLimit;
        var reviews = request.Filter switch
        {
            ReviewFilters.AgreementMissing => AgreementMissing(),
            ReviewFilters.ApprovalEnding => ApprovalEnding(),
            _ => Waiting()
        };
        if (request.Cursor is { } value && PageCursor.TryRead(value, out var cursor))
        {
            reviews = reviews.Where(row => row.At > cursor.OccurredAt
                || (row.At == cursor.OccurredAt && row.Id.CompareTo(cursor.Id) > 0));
        }

        // One more than asked for shows whether another page exists.
        var found = await reviews.OrderBy(row => row.At).ThenBy(row => row.Id).Take(limit + 1).ToListAsync(cancellationToken);
        var page = found.Take(limit).ToList();
        return new ReviewPage(page, found.Count > limit ? new PageCursor(page[^1].At, page[^1].Id).Write() : null);
    }

    private IQueryable<ReviewResponse> Waiting() => (
        from submission in context.Submissions
        join brand in context.Brands on submission.BrandId equals brand.Id
        where submission.Status == SubmissionStatus.Submitted
        select new ReviewResponse
        {
            Id = submission.Id, Kind = "submission", BrandId = brand.Id, BrandName = brand.Name,
            At = submission.SubmittedAt!.Value
        }).Concat(
        from channel in context.Channels
        join brand in context.Brands on channel.BrandId equals brand.Id
        where channel.Status == ChannelStatus.Review && channel.RemovedAt == null
        select new ReviewResponse
        {
            Id = channel.Id, Kind = "channel", BrandId = brand.Id, BrandName = brand.Name, At = channel.ReviewAt!.Value
        });

    private IQueryable<ReviewResponse> AgreementMissing()
    {
        var current = agreements.Current.Number;
        return
            from owner in context.Memberships
            join brand in context.Brands on owner.BrandId equals brand.Id
            where owner.Role == BrandRoles.Owner && owner.EndedAt == null
                && !context.AgreementAcceptances.Any(row => row.BrandId == owner.BrandId
                    && row.AccountId == owner.AccountId && row.AgreementVersion == current)
            select new ReviewResponse
            {
                Id = brand.Id, Kind = "agreement", BrandId = brand.Id, BrandName = brand.Name, At = owner.StartedAt
            };
    }

    private IQueryable<ReviewResponse> ApprovalEnding()
    {
        var now = time.GetUtcNow();
        var soon = now.AddDays(EndingDays);
        return
            from approval in context.Approvals.Where(Approval.CountsAt(now))
            join brand in context.Brands on approval.BrandId equals brand.Id
            where approval.ValidUntil <= soon
            select new ReviewResponse
            {
                Id = approval.Id, Kind = "approval", BrandId = brand.Id, BrandName = brand.Name, At = approval.ValidUntil
            };
    }
}

internal sealed class ListReviewsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/admin/reviews",
                async ([AsParameters] ListReviewsQuery query, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(query, cancellationToken)).ToHttpResult(page => TypedResults.Ok(page)))
            .RequirePermission(Permissions.VerificationRead)
            .Produces<ReviewPage>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListReviews")
            .WithTags("Admin");
}
