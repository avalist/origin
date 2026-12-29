using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ListChannels;

internal sealed record ListChannelsQuery : IQuery<Result<IReadOnlyList<ChannelResponse>>>;

/// <summary>
/// <c>Check</c> is the one in progress, or the latest one if that was refused. A channel can have both a verification
/// and a check, because a new check does not end a verification.
/// </summary>
internal sealed record ChannelResponse(
    Guid Id, string Type, string Address, ChannelVerificationResponse? Verification, ChannelCheckResponse? Check);

/// <summary>
/// <c>Status</c> is <c>open</c> until the owner asks for the check, then <c>waiting</c>, or <c>refused</c>. <c>Code</c>
/// is there while it is open or waiting.
/// </summary>
internal sealed record ChannelCheckResponse(
    string Status, string? Code, DateTimeOffset? SubmittedAt, DateTimeOffset? DecidedAt, string? RefusalReason)
{
    public static ChannelCheckResponse Of(ChannelCheck check) => new(
        check.Status, check.IsInProgress ? check.Code : null, check.SubmittedAt, check.DecidedAt, check.RefusalReason);
}

internal sealed class ListChannelsQueryHandler(SellerDbContext context, IBrandContext caller, TimeProvider time)
    : IQueryHandler<ListChannelsQuery, Result<IReadOnlyList<ChannelResponse>>>
{
    public async Task<Result<IReadOnlyList<ChannelResponse>>> Handle(
        ListChannelsQuery request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var channels = await context.LoadChannelsAsync(caller.BrandId, cancellationToken);
        return Result<IReadOnlyList<ChannelResponse>>.Success([.. channels.Select(state => new ChannelResponse(
            state.Channel.Id, state.Channel.Type, state.Channel.Address, state.VerificationAt(now),
            state.Check is { } check ? ChannelCheckResponse.Of(check) : null))]);
    }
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
