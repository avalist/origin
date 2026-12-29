using Microsoft.EntityFrameworkCore;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>
/// The latest verification of the current address. <c>Status</c> is <c>verified</c>, <c>expired</c> or
/// <c>withdrawn</c>.
/// </summary>
internal sealed record ChannelVerificationResponse(
    string Status, DateTimeOffset VerifiedAt, DateTimeOffset ValidUntil, DateTimeOffset? WithdrawnAt,
    string? WithdrawalReason)
{
    public static ChannelVerificationResponse Of(ChannelCheck check, DateTimeOffset now) => new(
        check switch
        {
            { WithdrawnAt: not null } => "withdrawn",
            _ => check.ValidUntil > now ? "verified" : "expired"
        },
        check.DecidedAt!.Value, check.ValidUntil!.Value, check.WithdrawnAt, check.WithdrawalReason);
}

/// <summary>What the checks of a channel's current address say about it.</summary>
/// <param name="Verified">The latest check that verified it, also if that has ended.</param>
/// <param name="Check">The check in progress, or the latest one if that was refused.</param>
internal sealed record ChannelState(Channel Channel, ChannelCheck? Verified, ChannelCheck? Check)
{
    public ChannelVerificationResponse? VerificationAt(DateTimeOffset now) =>
        Verified is null ? null : ChannelVerificationResponse.Of(Verified, now);
}

internal static class ChannelStates
{
    /// <summary>The channels of a brand that were not removed, oldest first.</summary>
    public static async Task<IReadOnlyList<ChannelState>> LoadChannelsAsync(
        this SellerDbContext context, Guid brandId, CancellationToken cancellationToken)
    {
        var channels = await context.Channels.AsNoTracking()
            .Where(row => row.BrandId == brandId && row.RemovedAt == null)
            .OrderBy(row => row.CreatedAt).ThenBy(row => row.Id).ToListAsync(cancellationToken);
        var checks = (await context.ChannelChecks.AsNoTracking().Where(row => row.BrandId == brandId)
            .ToListAsync(cancellationToken)).ToLookup(row => (row.ChannelId, row.AddressVersion));
        return [.. channels.Select(channel => StateOf(channel, [.. checks[(channel.Id, channel.AddressVersion)]]))];
    }

    private static ChannelState StateOf(Channel channel, List<ChannelCheck> checks)
    {
        var lastDecided = checks.Where(row => row.DecidedAt is not null).MaxBy(row => row.DecidedAt);
        return new(
            channel,
            checks.Where(row => row.Status == ChannelCheckStatus.Verified).MaxBy(row => row.DecidedAt),
            checks.Find(row => row.IsInProgress)
                ?? (lastDecided?.Status == ChannelCheckStatus.Refused ? lastDecided : null));
    }
}
