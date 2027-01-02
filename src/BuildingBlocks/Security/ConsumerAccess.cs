using Microsoft.AspNetCore.Builder;

namespace Origin.BuildingBlocks.Security;

public static class ConsumerAccess
{
    /// <summary>The Identity module defines it.</summary>
    public const string Policy = "consumer-session";

    /// <summary>Needs a signed-in consumer. A session of a portal does not count, and the portals refuse a consumer's.</summary>
    public static TBuilder RequireConsumer<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.RequireAuthorization(Policy);
}
