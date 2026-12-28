using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Features.Shared;
using Origin.Modules.Operations.Infrastructure;

namespace Origin.Modules.Operations.Features.PauseStage;

/// <summary>Takes no version: a pause must work whatever else is happening.</summary>
internal sealed record PauseStageCommand(Guid? BrandId, string Reason, string? AlternateChannel)
    : ICommand<Result>, IStageRequest
{
    [JsonIgnore]
    public string Activity { get; init; } = "";
}

internal sealed class PauseStageValidator : AbstractValidator<PauseStageCommand>
{
    public PauseStageValidator()
    {
        this.CheckScope();
        RuleFor(command => command.Reason).IsReason();
        RuleFor(command => command.AlternateChannel)
            .Must((command, value) => string.IsNullOrWhiteSpace(value)
                ? Activity.Find(command.Activity) is not { IsCaseAccess: true }
                : StageValidation.IsText(value, 1, StageLimits.AlternateChannel))
            .WithErrorCode("alternate_channel_required")
            .WithMessage("Name the safe channel that people with a case can use instead, in at most 300 characters.");
    }
}

internal sealed class PauseStageCommandHandler(StageStore store, IBrandDirectory brands, TimeProvider time)
    : ICommandHandler<PauseStageCommand, Result>
{
    public async Task<Result> Handle(PauseStageCommand request, CancellationToken cancellationToken)
    {
        if (Activity.Find(request.Activity) is not { } activity)
            return StageError.Unknown();
        if (request.BrandId is { } brandId && !await brands.ExistsAsync(brandId, cancellationToken))
            return StageError.BrandUnknown();

        // Each failed save means that another change was saved, so this ends as soon as the others do.
        while (true)
        {
            var state = await store.GetAsync(activity.Code, request.BrandId, cancellationToken);
            if (state.Pause is not null)
                return Result.Success();

            store.Record(state, state.PauseWith(
                new StagePause
                {
                    Reason = request.Reason.Trim(),
                    AlternateChannel = string.IsNullOrWhiteSpace(request.AlternateChannel) ? null : request.AlternateChannel.Trim(),
                    PausedAt = time.GetUtcNow()
                },
                store.OperatorId));
            if (await store.TrySaveAsync(cancellationToken))
                return Result.Success();
        }
    }
}

internal sealed class PauseStageEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{StageEndpoints.Path}/{{activity}}/pause",
                async (string activity, PauseStageCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Activity = activity }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .AsStageChange("PauseStage");
}
