using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ListChannels;

internal sealed record ListChannelsQuery : IQuery<Result<IReadOnlyList<ChannelResponse>>>;

/// <summary>
/// <c>Status</c> is <c>live</c>, <c>review</c> or <c>refused</c>. Only a live one can be public. <c>ReviewCause</c> is
/// <c>open_review</c>, <c>duplicate_address</c> or <c>operator</c>, and stays after the review. <c>ReviewReason</c> and
/// <c>DecisionReason</c> are what operators wrote for the owner when they put the channel into review and refused it.
/// </summary>
internal sealed record ChannelResponse(
    Guid Id, string Type, string Address, string Status, string? ReviewCause, string? ReviewReason,
    string? DecisionReason);

internal sealed class ListChannelsQueryHandler(SellerDbContext context, IBrandContext caller)
    : IQueryHandler<ListChannelsQuery, Result<IReadOnlyList<ChannelResponse>>>
{
    public async Task<Result<IReadOnlyList<ChannelResponse>>> Handle(
        ListChannelsQuery request, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<ChannelResponse>>.Success(
            await context.CurrentChannels(caller.BrandId)
                .Select(row => new ChannelResponse(row.Id, row.Type, row.Address, row.Status, row.ReviewCause,
                    row.ReviewReason, row.DecisionReason))
                .ToListAsync(cancellationToken));
}

internal sealed class ListChannelsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(ChannelChanges.Path,
                async (ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ListChannelsQuery(), cancellationToken))
                        .ToHttpResult(channels => TypedResults.Ok(channels)))
            .RequireBrandOwner()
            .Produces<IReadOnlyList<ChannelResponse>>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListChannels")
            .WithTags("Brand");
}
