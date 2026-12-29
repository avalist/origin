using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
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

    public const string AdminCheckPath = $"{AdminPath}/checks/{{checkId:guid}}";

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

    /// <summary>The check that is open or waits, or null. It is always one of the current address.</summary>
    public static Task<ChannelCheck?> FindCheckInProgressAsync(
        this SellerDbContext context, Channel channel, CancellationToken cancellationToken) =>
        context.ChannelChecks.SingleOrDefaultAsync(
            row => row.BrandId == channel.BrandId && row.ChannelId == channel.Id
                && (row.Status == ChannelCheckStatus.Open || row.Status == ChannelCheckStatus.Waiting),
            cancellationToken);

    /// <summary>Fails unless the check waits for a decision. Lock the brand first.</summary>
    public static async Task<Result<ChannelCheck>> FindWaitingCheckAsync(
        this SellerDbContext context, Guid brandId, Guid channelId, Guid checkId, CancellationToken cancellationToken) =>
        await context.ChannelChecks.SingleOrDefaultAsync(
            row => row.BrandId == brandId && row.ChannelId == channelId && row.Id == checkId, cancellationToken) switch
        {
            null => ChannelError.Unknown(),
            { Status: ChannelCheckStatus.Waiting } check => check,
            _ => ChannelError.CheckChanged()
        };

    public static AuditTarget ToAuditTarget(this Channel channel) => ChannelTarget(channel.Id);

    public static AuditTarget ChannelTarget(Guid id) => new("channel", id.ToString());
}
