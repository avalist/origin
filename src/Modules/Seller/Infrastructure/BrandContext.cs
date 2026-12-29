using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Infrastructure;

/// <summary>An account's active place in a brand, with what it may do there.</summary>
internal sealed record ActiveMembership(Guid Id, Guid BrandId, BrandRole Role, IReadOnlyList<string> Rights);

/// <summary>
/// The membership of the caller, read once per request and never kept longer, so that removal and a change of rights
/// apply to the next request.
/// </summary>
internal sealed class BrandContext(SellerDbContext context) : IBrandContext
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
        _read = (accountId, membership);
        return membership;
    }

    public async Task<bool> StillHasRightAsync(string right, CancellationToken cancellationToken) =>
        _read is { } read && await ReadAsync(read.AccountId, cancellationToken) is { } current
        && current.Id == MembershipId && current.BrandId == BrandId && current.Rights.Contains(right);

    private async Task<ActiveMembership?> ReadAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var row = await context.Memberships.AsNoTracking()
            .SingleOrDefaultAsync(item => item.AccountId == accountId && item.EndedAt == null, cancellationToken);
        if (row is null)
            return null;

        if (row.Role == BrandRoles.Owner)
            return new(row.Id, row.BrandId, BrandRole.Owner, BrandRights.All);

        var rights = await context.MembershipRights
            .Where(item => item.BrandId == row.BrandId && item.MembershipId == row.Id)
            .Select(item => item.Right)
            .ToListAsync(cancellationToken);
        return new(row.Id, row.BrandId, BrandRole.Staff, [.. BrandRights.All.Where(rights.Contains)]);
    }
}
