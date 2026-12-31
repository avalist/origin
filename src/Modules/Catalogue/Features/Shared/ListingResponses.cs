using System.Linq.Expressions;
using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.Catalogue.Features.Shared;

/// <summary>
/// The latest version of a product. <c>Status</c> is <c>published</c>, <c>review</c>, <c>refused</c> or
/// <c>unpublished</c>. The other fields are those of <see cref="ListingRevisionResponse"/>.
/// </summary>
internal sealed record ListingReviewResponse(
    Guid Id, int Number, string Status, string? ReviewCause, string? ReviewReason, string? DecisionReason);

/// <summary>The latest version with the version of the draft that it holds.</summary>
internal sealed record LatestRevision(ListingReviewResponse Review, int DraftVersion)
{
    public static Expression<Func<ListingRevision, LatestRevision>> Of { get; } = row => new LatestRevision(
        new ListingReviewResponse(row.Id, row.Number, row.Status, row.ReviewCause, row.ReviewReason, row.DecisionReason),
        row.DraftVersion);
}

/// <summary>
/// <c>Status</c> is <c>published</c>, <c>review</c>, <c>refused</c>, <c>unpublished</c> or <c>replaced</c>.
/// <c>SubmittedAt</c> is when the brand published it. <c>ReviewAt</c> and <c>ReviewCause</c>, which is
/// <c>first_product</c>, <c>open_review</c> or <c>operator</c>, are those of the latest review, also after it ended.
/// <c>ReviewReason</c> is what the operator who started it wrote for the brand. <c>DecidedAt</c> and
/// <c>DecisionReason</c> are those of the latest decision, and the reason is null if the version passed.
/// </summary>
internal sealed record ListingRevisionResponse(
    Guid Id, int Number, string Status, DateTimeOffset SubmittedAt, string? ReviewCause, string? ReviewReason,
    DateTimeOffset? ReviewAt, DateTimeOffset? DecidedAt, string? DecisionReason, DateTimeOffset? UnpublishedAt)
{
    /// <summary>Reads only what the summary needs, so that a history does not load the content.</summary>
    public static Expression<Func<ListingRevision, ListingRevisionResponse>> Of { get; } = row => new ListingRevisionResponse(
        row.Id, row.Number, row.Status, row.SubmittedAt, row.ReviewCause, row.ReviewReason, row.ReviewAt, row.DecidedAt,
        row.DecisionReason, row.UnpublishedAt);

    /// <summary>For a version that is already loaded.</summary>
    public static ListingRevisionResponse From(ListingRevision row) => new(
        row.Id, row.Number, row.Status, row.SubmittedAt, row.ReviewCause, row.ReviewReason, row.ReviewAt, row.DecidedAt,
        row.DecisionReason, row.UnpublishedAt);
}
