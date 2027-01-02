using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ListEnforcement;

/// <summary>Every action about a brand, newest first, as operators see it.</summary>
internal sealed record ListEnforcementQuery(Guid BrandId) : IQuery<Result<IReadOnlyList<EnforcementResponse>>>;

internal sealed class ListEnforcementQueryHandler(SellerDbContext context)
    : IQueryHandler<ListEnforcementQuery, Result<IReadOnlyList<EnforcementResponse>>>
{
    public async Task<Result<IReadOnlyList<EnforcementResponse>>> Handle(
        ListEnforcementQuery request, CancellationToken cancellationToken)
    {
        if (!await context.Brands.AnyAsync(row => row.Id == request.BrandId, cancellationToken))
            return BrandError.Unknown();

        var actions = await context.EnforcementOf(request.BrandId).ToListAsync(cancellationToken);
        return actions.ConvertAll(EnforcementResponse.Of);
    }
}

/// <summary>The same for the owner of the brand, without the notes and without who acted.</summary>
internal sealed record ListOwnEnforcementQuery : IQuery<IReadOnlyList<OwnerEnforcementResponse>>;

/// <summary>
/// <c>Kind</c> is <c>warning</c>, <c>restriction</c> or <c>termination</c>, and <c>Target</c> is <c>brand</c>,
/// <c>product</c>, <c>storefront</c> or <c>update</c>. All but a warning hide the target until <c>LiftedAt</c>.
/// <c>ProductId</c> and <c>ProductTitle</c>, from that time, are null unless it is a product, and <c>UpdateId</c> and
/// <c>UpdateText</c> unless it is an update.
/// </summary>
internal sealed record OwnerEnforcementResponse(
    Guid Id, string Kind, string Target, Guid? ProductId, string? ProductTitle, string Reason, DateTimeOffset CreatedAt,
    DateTimeOffset? LiftedAt, string? LiftReason, Guid? UpdateId, string? UpdateText);

internal sealed class ListOwnEnforcementQueryHandler(SellerDbContext context, IBrandContext caller)
    : IQueryHandler<ListOwnEnforcementQuery, IReadOnlyList<OwnerEnforcementResponse>>
{
    public async Task<IReadOnlyList<OwnerEnforcementResponse>> Handle(
        ListOwnEnforcementQuery request, CancellationToken cancellationToken) =>
        await context.EnforcementOf(caller.BrandId)
            .Select(row => new OwnerEnforcementResponse(
                row.Id, row.Kind, row.Target, row.ProductId, row.ProductTitle, row.Reason, row.CreatedAt, row.LiftedAt,
                row.LiftReason, row.UpdateId, row.UpdateText))
            .ToListAsync(cancellationToken);
}

internal static class EnforcementHistory
{
    public static IQueryable<EnforcementAction> EnforcementOf(this SellerDbContext context, Guid brandId) =>
        context.EnforcementActions.AsNoTracking().Where(row => row.BrandId == brandId)
            .OrderByDescending(row => row.CreatedAt).ThenByDescending(row => row.Id);
}

internal sealed class ListEnforcementEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet(EnforcementChanges.AdminPath,
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ListEnforcementQuery(id), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .RequirePermission(Permissions.EnforcementManage)
            .Produces<IReadOnlyList<EnforcementResponse>>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("ListEnforcement")
            .WithTags("Admin");

        endpoints.MapGet("/brand/enforcement",
                async (ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(new ListOwnEnforcementQuery(), cancellationToken)))
            .RequireBrandOwner()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListOwnEnforcement")
            .WithTags("Brand");
    }
}
