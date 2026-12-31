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

/// <summary>An owner says that the code is on their channel, and an operator must look.</summary>
/// <param name="AggregateId">The channel.</param>
/// <param name="AggregateVersion">The version of its address.</param>
public sealed record ChannelSubmitted(
    Guid AggregateId, int AggregateVersion, Guid BrandId, DateTimeOffset SubmittedAt) : IIntegrationEvent
{
    public static string EventType => "seller.channel_submitted.v1";
}

/// <summary>An operator verified or refused a channel, or withdrew its verification.</summary>
/// <param name="AggregateId">The channel.</param>
/// <param name="AggregateVersion">The version of its address.</param>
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
