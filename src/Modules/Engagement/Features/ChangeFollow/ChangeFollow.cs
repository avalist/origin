using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.ChangeFollow;

internal sealed record FollowBrandCommand(Guid BrandId) : ICommand<Result>;

/// <summary>It always works, also for a brand that is hidden or was never followed.</summary>
internal sealed record UnfollowBrandCommand(Guid BrandId) : ICommand<Result>;

internal sealed class FollowBrandHandler(EngagementDbContext context, IConsumerContext consumers, ShownBrands brands,
    IActivityGate gate, IMarketingCounts counts, TimeProvider time) : ICommandHandler<FollowBrandCommand, Result>
{
    public async Task<Result> Handle(FollowBrandCommand request, CancellationToken cancellationToken)
    {
        var (consumerId, brandId) = (await consumers.GetIdAsync(cancellationToken), request.BrandId);
        if (!(await brands.FindAsync([brandId], cancellationToken)).ContainsKey(brandId))
            return PublicPageError.Unknown();
        var allowed = await gate.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed;
        // As for favorites: without this brand, and requests at the same moment can go a little over it.
        if (await context.Follows.CountAsync(
                row => row.ConsumerId == consumerId && row.BrandId != brandId, cancellationToken) >= Follow.Limit)
            return EngagementError.SavedLimit();

        var isNew = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO engagement.follows (consumer_id, brand_id, created_at)
            VALUES ({consumerId}, {brandId}, {time.GetUtcNow()}) ON CONFLICT DO NOTHING
            """, cancellationToken) == 1;
        if (isNew)
            await counts.FollowedAsync(brandId, consumerId);
        return Result.Success();
    }
}

internal sealed class UnfollowBrandHandler(EngagementDbContext context, IConsumerContext consumers)
    : ICommandHandler<UnfollowBrandCommand, Result>
{
    public async Task<Result> Handle(UnfollowBrandCommand request, CancellationToken cancellationToken)
    {
        var consumerId = await consumers.GetIdAsync(cancellationToken);
        await context.Follows.Where(row => row.ConsumerId == consumerId && row.BrandId == request.BrandId)
            .ExecuteDeleteAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChangeFollowEndpoints : IEndpoint
{
    private const string Path = $"{SavedEndpoints.Path}/follows/{{brandId:guid}}";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPut(Path, async (Guid brandId, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new FollowBrandCommand(brandId), cancellationToken)).ToHttpResult(TypedResults.NoContent))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("FollowBrand")
            .WithTags(SavedEndpoints.Tag);
        endpoints.MapDelete(Path, async (Guid brandId, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new UnfollowBrandCommand(brandId), cancellationToken)).ToHttpResult(TypedResults.NoContent))
            .RequireConsumer()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("UnfollowBrand")
            .WithTags(SavedEndpoints.Tag);
    }
}
