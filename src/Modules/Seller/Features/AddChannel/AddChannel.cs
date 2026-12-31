using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.AddChannel;

/// <summary><c>Type</c> is one of <see cref="ChannelTypes.All"/>.</summary>
internal sealed record AddChannelCommand(string Type, string Address) : ICommand<Result<AddedChannelResponse>>;

/// <summary><c>Status</c> is <c>live</c>, or <c>review</c> if an operator must look first.</summary>
internal sealed record AddedChannelResponse(Guid Id, string Status);

internal sealed class AddChannelValidator : AbstractValidator<AddChannelCommand>
{
    public AddChannelValidator() =>
        RuleFor(command => command.Type).Must(value => ChannelTypes.All.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("type_invalid")
            .WithMessage("Choose from: website, facebook, instagram, line, tiktok, shopee, lazada, other.");
}

internal sealed class AddChannelCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, IActorContext actor,
    RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<AddChannelCommand, Result<AddedChannelResponse>>
{
    public async Task<Result<AddedChannelResponse>> Handle(AddChannelCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return Result<AddedChannelResponse>.Failure(allowed.Errors);

        var normalized = ChannelAddress.Normalize(request.Type, request.Address);
        if (!normalized.TryGetValue(out var address))
            return Result<AddedChannelResponse>.Failure(normalized.Errors);

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();
        if (await context.Channels.CountAsync(
                row => row.BrandId == caller.BrandId && row.RemovedAt == null, cancellationToken) >= Channel.Limit)
            return ChannelError.Limit();

        var use = await context.LockAddressUseAsync(caller.BrandId, address, cancellationToken);
        var channel = Channel.Add(caller.BrandId, request.Type, address, use, time.GetUtcNow());
        context.Add(channel);
        if (channel.Status == ChannelStatus.Review)
        {
            context.KeepOpenReview(channel, use);
            context.AppendEvent(channel.ToSubmitted(), recovery, time);
        }

        context.AuditByOwner(AuditActions.ChannelAdded, channel.ToAuditTarget(), caller, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new AddedChannelResponse(channel.Id, channel.Status);
    }
}

internal sealed class AddChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(ChannelChanges.Path,
                async (AddChannelCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(channel => TypedResults.Ok(channel)))
            .RequireBrandOwner()
            .Produces<AddedChannelResponse>()
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .WithName("AddChannel")
            .WithTags("Brand");
}
