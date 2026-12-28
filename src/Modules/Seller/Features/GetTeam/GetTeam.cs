using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetTeam;

internal sealed record GetTeamQuery : IQuery<TeamResponse>;

/// <summary><c>Version</c> is sent back when the rights are changed.</summary>
internal sealed record TeamMemberResponse(
    Guid Id, string Email, string Role, IReadOnlyList<string> Rights, int Version, DateTimeOffset StartedAt)
{
    public override string ToString() => nameof(TeamMemberResponse);
}

/// <summary>
/// <c>Status</c> is <c>pending</c> or <c>expired</c>. <c>EmailStatus</c> is <c>waiting</c>,
/// <c>accepted_by_server</c>, <c>retrying</c>, <c>failed</c> or <c>off</c>. None of them means that the email
/// reached anyone.
/// </summary>
internal sealed record TeamInvitationResponse(
    Guid Id, string Email, IReadOnlyList<string> Rights, string Status, string EmailStatus, DateTimeOffset ExpiresAt,
    DateTimeOffset CreatedAt)
{
    public override string ToString() => nameof(TeamInvitationResponse);
}

/// <summary>The owner comes first, then staff by the time they joined. Invitations are the waiting staff ones.</summary>
internal sealed record TeamResponse(
    IReadOnlyList<TeamMemberResponse> Members, IReadOnlyList<TeamInvitationResponse> Invitations);

internal sealed class GetTeamQueryHandler(
    SellerDbContext context, IBrandContext caller, IBrandAccounts accounts, IInvitationEmailStatus emails,
    TimeProvider time)
    : IQueryHandler<GetTeamQuery, TeamResponse>
{
    public async Task<TeamResponse> Handle(GetTeamQuery request, CancellationToken cancellationToken)
    {
        var members = await context.Memberships.AsNoTracking()
            .Where(row => row.BrandId == caller.BrandId && row.EndedAt == null)
            .OrderBy(row => row.Role).ThenBy(row => row.StartedAt).ThenBy(row => row.Id)
            .ToListAsync(cancellationToken);
        var rights = (await context.MembershipRights.AsNoTracking()
                .Where(row => row.BrandId == caller.BrandId)
                .ToListAsync(cancellationToken))
            .ToLookup(row => row.MembershipId, row => row.Right);
        var addresses = await accounts.FindEmailsAsync([.. members.Select(row => row.AccountId)], cancellationToken);
        var invitations = await context.Invitations.AsNoTracking()
            .Where(row => row.BrandId == caller.BrandId && row.Role == BrandRoles.Staff
                && row.Status == InvitationStatus.Pending)
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .ToListAsync(cancellationToken);
        var sent = await emails.FindAsync([.. invitations.Select(row => row.Id)], cancellationToken);
        var now = time.GetUtcNow();

        return new TeamResponse(
            [.. members.Select(member => new TeamMemberResponse(
                member.Id, addresses.GetValueOrDefault(member.AccountId) ?? "", member.Role,
                member.Role == BrandRoles.Owner ? BrandRights.All : rights[member.Id].ToList().Ordered(),
                member.Version, member.StartedAt))],
            [.. invitations.Select(invitation =>
            {
                var (status, emailStatus) = invitation.Describe(now, sent);
                return new TeamInvitationResponse(
                    invitation.Id, invitation.Email, invitation.Rights, status, emailStatus!, invitation.ExpiresAt,
                    invitation.CreatedAt);
            })]);
    }
}

internal sealed class GetTeamEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(TeamChanges.Path,
                async (ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(new GetTeamQuery(), cancellationToken)))
            .RequireBrandOwner()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("GetTeam")
            .WithTags("Brand");
}
