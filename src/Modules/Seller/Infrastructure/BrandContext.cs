using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.CheckInactivity;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>An account's active place in a brand, with what it may do there.</summary>
/// <param name="Id">The membership.</param>
/// <param name="BrandId">The brand.</param>
/// <param name="Role">Owner or staff.</param>
/// <param name="Rights">All of them for an owner.</param>
/// <param name="LastActiveOn">The brand's last active day before this request, or null.</param>
internal sealed record ActiveMembership(
    Guid Id, Guid BrandId, BrandRole Role, IReadOnlyList<string> Rights, DateOnly? LastActiveOn);

/// <summary>
/// The membership of the caller, read once per request and never kept longer, so that removal and a change of rights
/// apply to the next request. Reading it also records that the brand is active today.
/// </summary>
internal sealed class BrandContext(
    SellerDbContext context, BrandInactivity inactivity, RecoverySettings recovery, TimeProvider time) : IBrandContext
{
    private (Guid AccountId, ActiveMembership? Membership)? _read;

    /// <summary>Set when an access check passes.</summary>
    public ActiveMembership? Admitted { private get; set; }

    public Guid BrandId => Current.BrandId;

    public Guid MembershipId => Current.Id;

    public BrandRole Role => Current.Role;

    private ActiveMembership Current =>
        Admitted ?? throw new InvalidOperationException("No brand access check has passed for this request.");

    public async Task<ActiveMembership?> FindAsync(Guid accountId, CancellationToken cancellationToken)
    {
        if (_read is { } read && read.AccountId == accountId)
            return read.Membership;

        var membership = await ReadAsync(accountId, cancellationToken);
        if (membership is not null)
            await RecordActivityAsync(membership, cancellationToken);
        _read = (accountId, membership);
        return membership;
    }

    /// <summary>
    /// Writes once a day. Never changes an inactive brand, because signing in alone does not show its products again.
    /// </summary>
    private async Task RecordActivityAsync(ActiveMembership membership, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var today = BrandInactivity.DayOf(now);
        if (membership.LastActiveOn >= today || inactivity.IsInactive(membership.LastActiveOn, now))
            return;

        // The update repeats the condition, so that only one of several requests at once records the day.
        var brandId = membership.BrandId;
        var oldest = inactivity.OldestActiveDay(now);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.Brands
                .Where(row => row.Id == brandId
                    && (row.LastActiveOn == null || (row.LastActiveOn < today && row.LastActiveOn >= oldest)))
                .ExecuteUpdateAsync(set => set.SetProperty(row => row.LastActiveOn, today), cancellationToken) == 0)
            return;
        context.AppendEvent(
            new BrandInactivityCheck(brandId, today, InactivityStep.Warn), recovery, time, inactivity.WarnsAt(today));
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<bool> StillHasRightAsync(string right, CancellationToken cancellationToken) =>
        _read is { } read && await ReadAsync(read.AccountId, cancellationToken) is { } current
        && current.Id == MembershipId && current.BrandId == BrandId && current.Rights.Contains(right);

    private async Task<ActiveMembership?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var found = await (
            from item in context.Memberships.AsNoTracking()
            join brand in context.Brands on item.BrandId equals brand.Id
            where item.AccountId == accountId && item.EndedAt == null
            select new { Membership = item, brand.LastActiveOn }).SingleOrDefaultAsync(cancellationToken);
        if (found is null)
            return null;

        var row = found.Membership;

        if (row.Role == BrandRoles.Owner)
            return new(row.Id, row.BrandId, BrandRole.Owner, BrandRights.All, found.LastActiveOn);

        var rights = await context.MembershipRights
            .Where(item => item.BrandId == row.BrandId && item.MembershipId == row.Id)
            .Select(item => item.Right)
            .ToListAsync(cancellationToken);
        return new(row.Id, row.BrandId, BrandRole.Staff, [.. BrandRights.All.Where(rights.Contains)], found.LastActiveOn);
    }
}
