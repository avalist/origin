namespace Origin.BuildingBlocks.Marketing;

/// <summary>
/// Counts what visitors do, for marketing totals. The Reporting module implements it. Call it within the visitor's
/// request, after every check for showing the brand or product has passed. It never throws and says nothing about
/// the outcome, because a visitor must never notice a failure. It takes no cancellation token, because a visitor
/// who closes the page after clicking still counts.
/// </summary>
public interface IMarketingCounts
{
    /// <summary>A visitor opened a brand's storefront, or one product of the brand.</summary>
    /// <param name="brandId">The brand.</param>
    /// <param name="productId">Null for the storefront.</param>
    /// <param name="consumerId">Null for a guest.</param>
    Task ViewedAsync(Guid brandId, Guid? productId, Guid? consumerId);

    /// <summary>A visitor followed a link to where the brand sells.</summary>
    /// <param name="brandId">The brand.</param>
    /// <param name="productId">Null if the link is not for one product.</param>
    /// <param name="consumerId">Null for a guest.</param>
    Task ClickedOutAsync(Guid brandId, Guid? productId, Guid? consumerId);

    Task FavoritedAsync(Guid brandId, Guid productId, Guid consumerId);

    Task FollowedAsync(Guid brandId, Guid consumerId);
}
