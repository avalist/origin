using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What the owner's changes to the team share.</summary>
internal static class TeamChanges
{
    public const string Path = "/brand/team";

    /// <summary>
    /// Locks the caller's brand. False if the caller stopped being its owner after the access check, such as by an
    /// owner change that held the lock first.
    /// </summary>
    public static async Task<bool> LockTeamAsync(
        this SellerDbContext context, IBrandContext caller, CancellationToken cancellationToken)
    {
        await context.LockBrandAsync(caller.BrandId, cancellationToken);
        return await context.Memberships.AnyAsync(
            row => row.Id == caller.MembershipId && row.Role == BrandRoles.Owner && row.EndedAt == null,
            cancellationToken);
    }

    /// <summary>The team as it is now. Lock the brand first, and save the changes made to it afterwards.</summary>
    public static async Task<BrandTeam> LoadTeamAsync(
        this SellerDbContext context, Guid brandId, CancellationToken cancellationToken)
    {
        var active = await context.Memberships.Where(row => row.BrandId == brandId && row.EndedAt == null)
            .ToListAsync(cancellationToken);
        var pending = await context.Invitations
            .Where(row => row.BrandId == brandId && row.Status == InvitationStatus.Pending)
            .ToListAsync(cancellationToken);
        return new BrandTeam(brandId, active, pending);
    }

    /// <summary>The staff invitation emails of the last 24 hours.</summary>
    public static Task<int> CountRecentStaffEmailsAsync(
        this SellerDbContext context, Guid brandId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        var since = now.AddHours(-24);
        return context.InvitationSends.CountAsync(
            send => send.BrandId == brandId && send.SentAt > since
                && context.Invitations.Any(row => row.Id == send.InvitationId && row.Role == BrandRoles.Staff),
            cancellationToken);
    }

    public static Task<Membership?> FindMemberAsync(
        this SellerDbContext context, Guid brandId, Guid membershipId, CancellationToken cancellationToken) =>
        context.Memberships.SingleOrDefaultAsync(
            row => row.Id == membershipId && row.BrandId == brandId && row.EndedAt == null, cancellationToken);

    public static Task<Invitation?> FindStaffInvitationAsync(
        this SellerDbContext context, Guid brandId, Guid invitationId, CancellationToken cancellationToken) =>
        context.Invitations.SingleOrDefaultAsync(
            row => row.Id == invitationId && row.BrandId == brandId && row.Role == BrandRoles.Staff
                && row.Status == InvitationStatus.Pending,
            cancellationToken);

    /// <summary>A change by the owner to a member. The record names the brand as its scope.</summary>
    public static void AuditMember(
        this SellerDbContext context, string action, Membership membership, Guid actorId, TimeProvider time,
        AuditChanges? changes = null) =>
        context.AppendAudit(
            new AuditEntry(action, new AuditActor("brand_user", actorId.ToString()),
                new AuditTarget("membership", membership.Id.ToString()), AuditOutcome.Success)
            {
                Scope = new AuditTarget("brand", membership.BrandId.ToString()),
                Changes = changes
            },
            time);
}
