using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RefuseChannelCheck;

/// <summary>Ends the check. The owner sees the reason. An earlier verification stays in force.</summary>
internal sealed record RefuseChannelCheckCommand(string Reason) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid ChannelId { get; init; }

    [JsonIgnore]
    public Guid CheckId { get; init; }
}

internal sealed class RefuseChannelCheckValidator : AbstractValidator<RefuseChannelCheckCommand>
{
    public RefuseChannelCheckValidator() => RuleFor(command => command.Reason).OwnerReason();
}

internal sealed class RefuseChannelCheckCommandHandler(
    SellerDbContext context, IActivityGate activities, IActorContext actor, RecoverySettings recovery,
    TimeProvider time)
    : ICommandHandler<RefuseChannelCheckCommand, Result>
{
    public async Task<Result> Handle(RefuseChannelCheckCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var found = await context.FindWaitingCheckAsync(
            request.BrandId, request.ChannelId, request.CheckId, cancellationToken);
        if (!found.TryGetValue(out var check))
            return Result.Failure(found.Errors);

        check.Refuse(request.Reason, actor.AccountId!.Value, time.GetUtcNow());
        context.AuditByOperator(
            AuditActions.ChannelRefused, ChannelChanges.ChannelTarget(check.ChannelId), request.BrandId, actor, time);
        context.AppendEvent(new ChannelDecided(check.ChannelId, check.AddressVersion, check.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class RefuseChannelCheckEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.AdminCheckPath}/refuse",
                async (Guid id, Guid channelId, Guid checkId, RefuseChannelCheckCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(
                        command with { BrandId = id, ChannelId = channelId, CheckId = checkId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("RefuseChannelCheck")
            .WithTags("Admin");
}
