using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Invitations;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetBrand;

internal sealed record GetBrandQuery(Guid Id) : IQuery<Result<BrandDetailResponse>>;

/// <summary>
/// <c>Status</c> is <c>pending</c>, <c>expired</c>, <c>accepted</c> or <c>revoked</c>. <c>EmailStatus</c> is set
/// while the invitation is pending or expired: <c>waiting</c>, <c>accepted_by_server</c>, <c>retrying</c>,
/// <c>failed</c> or <c>off</c>. None of them means that the email reached anyone.
/// </summary>
internal sealed record OwnerInvitationResponse(
    Guid Id, string Email, string Status, string? EmailStatus, DateTimeOffset ExpiresAt, DateTimeOffset CreatedAt)
{
    public override string ToString() => nameof(OwnerInvitationResponse);
}

/// <summary>
/// <c>OwnerEmail</c> is the address of the active owner, or null without one. The invitations are the 20 newest,
/// newest first.
/// </summary>
internal sealed record BrandDetailResponse(
    Guid Id, string Name, IReadOnlyList<string> Categories, string OwnerState, string? OwnerEmail,
    DateTimeOffset CreatedAt, int Version, IReadOnlyList<OwnerInvitationResponse> OwnerInvitations)
{
    public override string ToString() => nameof(BrandDetailResponse);
}

internal sealed class GetBrandQueryHandler(
    SellerDbContext context, IInvitationEmailStatus emails, IBrandAccounts accounts, TimeProvider time)
    : IQueryHandler<GetBrandQuery, Result<BrandDetailResponse>>
{
    public async Task<Result<BrandDetailResponse>> Handle(GetBrandQuery request, CancellationToken cancellationToken)
    {
        var brand = await context.Brands.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == request.Id, cancellationToken);
        if (brand is null)
            return BrandError.Unknown();

        var now = time.GetUtcNow();
        var found = (await context.ToResponsesAsync([brand], now, cancellationToken))[0];
        var invitations = await context.Invitations.AsNoTracking()
            .Where(row => row.BrandId == brand.Id && row.Role == BrandRoles.Owner)
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id)
            .Take(20).ToListAsync(cancellationToken);
        var sent = await emails.FindAsync(
            [.. invitations.Where(row => row.Status == InvitationStatus.Pending).Select(row => row.Id)],
            cancellationToken);

        var owner = await context.Memberships
            .Where(row => row.BrandId == brand.Id && row.Role == BrandRoles.Owner && row.EndedAt == null)
            .Select(row => (Guid?)row.AccountId)
            .SingleOrDefaultAsync(cancellationToken);
        var ownerEmail = owner is { } accountId
            ? (await accounts.FindEmailsAsync([accountId], cancellationToken)).GetValueOrDefault(accountId)
            : null;

        return new BrandDetailResponse(
            found.Id, found.Name, found.Categories, found.OwnerState, ownerEmail, found.CreatedAt, found.Version,
            [.. invitations.Select(invitation =>
            {
                var isPending = invitation.Status == InvitationStatus.Pending;
                return new OwnerInvitationResponse(
                    invitation.Id, invitation.Email,
                    isPending && invitation.IsExpired(now) ? "expired" : invitation.Status,
                    isPending ? sent.GetValueOrDefault((invitation.Id, invitation.IssueNumber), "waiting") : null,
                    invitation.ExpiresAt, invitation.CreatedAt);
            })]);
    }
}

internal sealed class GetBrandEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{BrandResponses.Path}/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetBrandQuery(id), cancellationToken))
                        .ToHttpResult(brand => TypedResults.Ok(brand)))
            .RequirePermission(Permissions.BrandRead)
            .Produces<BrandDetailResponse>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("GetBrand")
            .WithTags("Admin");
}
