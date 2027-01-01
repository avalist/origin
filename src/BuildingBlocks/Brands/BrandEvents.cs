using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Brands;

/// <summary>
/// An owner submitted a version of their verification, and an operator must decide. Like the other events here it
/// holds IDs and never what was submitted, found or decided.
/// </summary>
/// <param name="AggregateId">The submission.</param>
public sealed record VerificationSubmitted(
    Guid AggregateId, int AggregateVersion, Guid BrandId, DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public static string EventType => "seller.verification_submitted.v1";
}

/// <summary>An operator decided a submission, or withdrew an approval.</summary>
/// <param name="AggregateId">The submission, or the approval that was withdrawn.</param>
public sealed record VerificationDecided(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "seller.verification_decided.v1";
}

/// <summary>
/// A channel went to review when its owner added or changed it, and an operator must decide. Not raised while the
/// channel was in review already.
/// </summary>
/// <param name="AggregateId">The channel.</param>
public sealed record ChannelSubmitted(
    Guid AggregateId, int AggregateVersion, Guid BrandId, DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public static string EventType => "seller.channel_submitted.v1";
}

/// <summary>An operator put a channel into review, passed it or refused it.</summary>
/// <param name="AggregateId">The channel.</param>
public sealed record ChannelDecided(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "seller.channel_decided.v1";
}

/// <summary>
/// A version of a product went to review when the brand published it, and an operator must decide. Not raised while the
/// product was in review already.
/// </summary>
/// <param name="AggregateId">The version.</param>
public sealed record ListingSubmitted(
    Guid AggregateId, int AggregateVersion, Guid BrandId, Guid ProductId, DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public static string EventType => "catalogue.listing_submitted.v1";
}

/// <summary>An operator put a version of a product into review, passed it or refused it.</summary>
/// <param name="AggregateId">The version.</param>
public sealed record ListingDecided(
    Guid AggregateId, int AggregateVersion, Guid BrandId, Guid ProductId) : IIntegrationEvent
{
    public static string EventType => "catalogue.listing_decided.v1";
}

/// <summary>
/// A version of a product became the published one: when the brand published it, or when it passed a review, also
/// unchanged. Not raised for a new price or availability.
/// </summary>
/// <param name="AggregateId">The version.</param>
public sealed record ListingPublished(
    Guid AggregateId, int AggregateVersion, Guid BrandId, Guid ProductId, DateTimeOffset PublishedAt) : IIntegrationEvent
{
    public static string EventType => "catalogue.listing_published.v1";
}

/// <summary>An owner sent a campaign, and an operator must decide. Raised each time it is sent.</summary>
/// <param name="AggregateId">The campaign.</param>
public sealed record CampaignSubmitted(
    Guid AggregateId, int AggregateVersion, Guid BrandId, DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public static string EventType => "campaigns.campaign_submitted.v1";
}

/// <summary>An operator approved, returned, refused or stopped a campaign.</summary>
/// <param name="AggregateId">The campaign.</param>
public sealed record CampaignDecided(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "campaigns.campaign_decided.v1";
}

/// <summary>
/// An approved campaign is hidden until an operator approves it again, because a product has a new version. Only a
/// message: what visitors see never depends on it.
/// </summary>
/// <param name="AggregateId">The campaign.</param>
/// <param name="OutdatedAt">When the new version was published.</param>
public sealed record CampaignOutdated(
    Guid AggregateId, int AggregateVersion, Guid BrandId, DateTimeOffset OutdatedAt) : IIntegrationEvent
{
    public static string EventType => "campaigns.campaign_outdated.v1";
}

/// <summary>An operator warned a brand, hid something of it, or lifted such an action.</summary>
/// <param name="AggregateId">The action.</param>
/// <param name="AggregateVersion">1 for the action itself and 2 when it is lifted.</param>
public sealed record EnforcementChanged(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "seller.enforcement_changed.v1";
}

/// <summary>Nobody from a brand has signed in for a long time, and its owner should hear about it.</summary>
/// <param name="AggregateId">The brand.</param>
/// <param name="AggregateVersion">1 for the warning and 2 when the products are hidden.</param>
public sealed record BrandInactive(Guid AggregateId, int AggregateVersion) : IIntegrationEvent
{
    public static string EventType => "seller.brand_inactive.v1";
}
