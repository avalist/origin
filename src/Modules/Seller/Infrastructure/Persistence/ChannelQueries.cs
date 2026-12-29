using Microsoft.EntityFrameworkCore;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Infrastructure.Persistence;

/// <summary>A channel with a check that counts.</summary>
internal sealed record VerifiedChannel
{
    public required Channel Channel { get; init; }
    public required ChannelCheck Check { get; init; }
}

internal static class ChannelQueries
{
    /// <summary>The one place that says which channels count as verified. One with two valid checks is there twice.</summary>
    public static IQueryable<VerifiedChannel> VerifiedChannels(this SellerDbContext context, DateTimeOffset now) =>
        from channel in context.Channels
        join check in context.ChannelChecks.Where(ChannelCheck.CountsAt(now))
            on new { channel.BrandId, ChannelId = channel.Id, channel.AddressVersion }
            equals new { check.BrandId, check.ChannelId, check.AddressVersion }
        where channel.RemovedAt == null
        select new VerifiedChannel { Channel = channel, Check = check };

    /// <summary>
    /// Holds the address until the current transaction ends, so that two brands cannot verify it at once. Take it
    /// after the lock on the brand, and look for other brands only afterwards.
    /// </summary>
    public static Task LockAddressAsync(
        this SellerDbContext context, string address, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"seller.channels:" + address}, 0))", cancellationToken);
}
