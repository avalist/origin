using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.GetShopAddress;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ChooseShopAddress;

/// <summary>Permanent. Nobody can change the slug afterwards.</summary>
internal sealed record ChooseShopAddressCommand(string Slug) : ICommand<Result>;

internal sealed class ChooseShopAddressCommandHandler(
    SellerDbContext context, IVerifiedBrands brands, IActivityGate activities, IBrandContext caller, IActorContext actor,
    TimeProvider time)
    : ICommandHandler<ChooseShopAddressCommand, Result>
{
    public async Task<Result> Handle(ChooseShopAddressCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return Result.Failure(TeamError.NoLongerOwner());
        if (await brands.FindAsync(caller.BrandId, cancellationToken) is null)
            return Result.Failure(ApprovalError.NotApproved());

        var brand = await context.Brands.SingleAsync(row => row.Id == caller.BrandId, cancellationToken);
        var isFirst = brand.Slug is null;
        var chosen = brand.ChooseSlug(request.Slug);
        if (chosen.IsFailure || !isFirst)
            return chosen;
        if (await context.Brands.AnyAsync(row => row.Slug == brand.Slug, cancellationToken))
            return Result.Failure(ShopAddressError.Taken());

        context.AuditByOwner(AuditActions.BrandAddressChosen, new AuditTarget("brand", brand.Id.ToString()), caller, actor,
            time, new AuditChanges("slug").Add("slug", null, brand.Slug));
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: SellerDbContext.UniqueSlug })
        {
            // Another brand chose it since the check above.
            return Result.Failure(ShopAddressError.Taken());
        }

        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChooseShopAddressEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut(GetShopAddressEndpoint.Path,
                async (ChooseShopAddressCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .WithName("ChooseShopAddress")
            .WithTags("Brand");
}
