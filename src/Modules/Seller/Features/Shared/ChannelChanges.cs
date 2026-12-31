using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What the changes of owners and operators to a channel share.</summary>
internal static class ChannelChanges
{
    public const string Path = "/brand/channels";

    /// <summary>One channel of a brand, for operators.</summary>
    public const string AdminPath = $"{BrandResponses.Path}/{{id:guid}}/channels/{{channelId:guid}}";

    /// <summary>Locks the caller's brand and returns its channel. Fails if there is none that they can change.</summary>
    public static async Task<Result<Channel>> LockChannelAsync(
        this SellerDbContext context, IBrandContext caller, Guid channelId, CancellationToken cancellationToken)
    {
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();
        return await context.FindChannelAsync(caller.BrandId, channelId, cancellationToken) is { } channel
            ? channel
            : ChannelError.Unknown();
    }

    public static Task<Channel?> FindChannelAsync(
        this SellerDbContext context, Guid brandId, Guid channelId, CancellationToken cancellationToken) =>
        context.Channels.SingleOrDefaultAsync(
            row => row.BrandId == brandId && row.Id == channelId && row.RemovedAt == null, cancellationToken);

    /// <summary>
    /// Locks the address and says what is known about it. Lock the brand first. Of two brands that start to use an
    /// address at once, the second one then sees the first.
    /// </summary>
    public static async Task<ChannelAddressUse> LockAddressUseAsync(
        this SellerDbContext context, Guid brandId, string address, CancellationToken cancellationToken)
    {
        await context.LockAddressAsync(address, cancellationToken);
        return new(
            await context.HasOpenReviewAsync(brandId, address, cancellationToken),
            await context.ChannelsInUse().AnyAsync(
                row => row.Address == address && row.BrandId != brandId, cancellationToken));
    }

    public static Task<bool> HasOpenReviewAsync(
        this SellerDbContext context, Guid brandId, string address, CancellationToken cancellationToken) =>
        context.ChannelOpenReviews.AnyAsync(
            row => row.BrandId == brandId && row.Address == address, cancellationToken);

    /// <summary>For a channel that went to review. The brand can have an open review of the address already.</summary>
    public static void KeepOpenReview(this SellerDbContext context, Channel channel, ChannelAddressUse use)
    {
        if (!use.HasOpenReview)
            context.Add(new ChannelOpenReview(channel.BrandId, channel.Address));
    }

    public static ChannelSubmitted ToSubmitted(this Channel channel) =>
        new(channel.Id, channel.Version, channel.BrandId, channel.ReviewAt!.Value);

    public static ChannelDecided ToDecided(this Channel channel) => new(channel.Id, channel.Version, channel.BrandId);

    public static AuditTarget ToAuditTarget(this Channel channel) => new("channel", channel.Id.ToString());
}
