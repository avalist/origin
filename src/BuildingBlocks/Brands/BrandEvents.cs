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
