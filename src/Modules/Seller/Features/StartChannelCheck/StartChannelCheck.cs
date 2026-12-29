using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.StartChannelCheck;

internal sealed record StartChannelCheckCommand(Guid ChannelId) : ICommand<Result<ChannelCodeResponse>>;

/// <summary>What the owner puts on the page. It works for one check of the current address.</summary>
internal sealed record ChannelCodeResponse(string Code);

internal sealed class StartChannelCheckCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, TimeProvider time)
    : ICommandHandler<StartChannelCheckCommand, Result<ChannelCodeResponse>>
{
    public async Task<Result<ChannelCodeResponse>> Handle(
        StartChannelCheckCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return Result<ChannelCodeResponse>.Failure(allowed.Errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockChannelAsync(caller, request.ChannelId, cancellationToken);
        if (!locked.TryGetValue(out var channel))
            return Result<ChannelCodeResponse>.Failure(locked.Errors);

        // Asking again, such as by a second click, keeps the code, which may already be on the page.
        if (await context.FindCheckInProgressAsync(channel, cancellationToken) is { } current)
            return new ChannelCodeResponse(current.Code);

        var check = ChannelCheck.Start(channel, time.GetUtcNow());
        context.Add(check);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ChannelCodeResponse(check.Code);
    }
}

internal sealed class StartChannelCheckEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.Path}/{{id:guid}}/checks",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new StartChannelCheckCommand(id), cancellationToken))
                        .ToHttpResult(code => TypedResults.Ok(code)))
            .RequireBrandOwner()
            .Produces<ChannelCodeResponse>()
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound)
            .WithName("StartChannelCheck")
            .WithTags("Brand");
}
