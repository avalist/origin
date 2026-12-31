using System.Text.Json.Serialization;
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

namespace Origin.Modules.Seller.Features.DecideChannel;

/// <summary>
/// <c>Decision</c> is <c>passed</c> or <c>refused</c>. Refusing needs <c>Reason</c>, which the owner sees. <c>Version</c>
/// is the one that the operator saw.
/// </summary>
internal sealed record DecideChannelCommand(int Version, string Decision, string? Reason) : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid ChannelId { get; init; }
}

internal sealed class DecideChannelValidator : AbstractValidator<DecideChannelCommand>
{
    public const string Passed = "passed";
    public const string Refused = "refused";

    public DecideChannelValidator()
    {
        RuleFor(command => command.Decision).Must(value => value is Passed or Refused)
            .WithErrorCode("decision_invalid").WithMessage("Choose passed or refused.");
        // Refused rather than ignored, so that nobody believes that the owner saw the note.
        When(command => command.Decision == Passed, () =>
                RuleFor(command => command.Reason).Null()
                    .WithErrorCode("reason_invalid").WithMessage("Passing has no reason."))
            .Otherwise(() => RuleFor(command => command.Reason).OwnerReason());
    }
}

/// <summary>Passes a channel also if another brand uses the address, because the operator saw that.</summary>
internal sealed class DecideChannelCommandHandler(
    SellerDbContext context, IActivityGate activities, IActorContext actor, RecoverySettings recovery,
    TimeProvider time)
    : ICommandHandler<DecideChannelCommand, Result>
{
    public async Task<Result> Handle(DecideChannelCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var channel = await context.FindChannelAsync(request.BrandId, request.ChannelId, cancellationToken);
        if (channel is null)
            return ChannelError.Unknown();

        var before = channel.Status;
        var (operatorId, now) = (actor.AccountId!.Value, time.GetUtcNow());
        var decided = request.Decision == DecideChannelValidator.Passed
            ? channel.Pass(request.Version, operatorId, now)
            : channel.Refuse(request.Version, request.Reason!, operatorId, now);
        if (decided.IsFailure)
            return decided;

        if (channel.Status == ChannelStatus.Live)
        {
            await context.ChannelOpenReviews
                .Where(row => row.BrandId == channel.BrandId && row.Address == channel.Address)
                .ExecuteDeleteAsync(cancellationToken);
        }

        context.AuditByOperator(
            AuditActions.ChannelDecided, channel.ToAuditTarget(), request.BrandId, actor, time,
            new AuditChanges("status").Add("status", before, channel.Status));
        context.AppendEvent(channel.ToDecided(), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class DecideChannelEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ChannelChanges.AdminPath}/decide",
                async (Guid id, Guid channelId, DecideChannelCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id, ChannelId = channelId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DecideChannel")
            .WithTags("Admin");
}
