using Microsoft.EntityFrameworkCore;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Infrastructure.Persistence;

internal static class ChannelQueries
{
    /// <summary>The channels of a brand that were not removed, oldest first.</summary>
    public static IQueryable<Channel> CurrentChannels(this SellerDbContext context, Guid brandId) =>
        context.Channels.AsNoTracking().Where(row => row.BrandId == brandId && row.RemovedAt == null)
            .OrderBy(row => row.CreatedAt).ThenBy(row => row.Id);

    /// <summary>The channels whose address counts as used when another brand wants it. A refused one does not.</summary>
    public static IQueryable<Channel> ChannelsInUse(this SellerDbContext context) =>
        context.Channels.Where(row => row.RemovedAt == null
            && (row.Status == ChannelStatus.Live || row.Status == ChannelStatus.Review));

    /// <summary>
    /// Holds the address until the current transaction ends, so that two brands cannot start to use it at once. Take it
    /// after the lock on the brand, and look for other brands only afterwards.
    /// </summary>
    public static Task LockAddressAsync(
        this SellerDbContext context, string address, CancellationToken cancellationToken) =>
        context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"seller.channels:" + address}, 0))", cancellationToken);
}
