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

namespace Origin.Modules.Operations.Features.ApproveStage;

/// <summary><c>Version</c> is the one the operator saw. It is zero if nothing had been recorded.</summary>
internal sealed record ApproveStageCommand(
    Guid? BrandId, int Version, IReadOnlyList<string> Gates, string PolicyVersion, string FounderName,
    DateOnly AuthorizedOn, string EvidenceReference, DateOnly? EndsOn)
    : ICommand<Result>, IStageRequest, IFounderAuthorized
{
    [JsonIgnore]
    public string Activity { get; init; } = "";
}

internal sealed class ApproveStageValidator : AbstractValidator<ApproveStageCommand>
{
    private static readonly string[] Gates = ["L1", "L2"];

    public ApproveStageValidator(TimeProvider time)
    {
        this.CheckScope();
        this.CheckAuthorization(time);
        RuleFor(command => command.Gates)
            .Must(gates => gates is { Count: > 0 } && gates.All(gate => Gates.Contains(gate, StringComparer.Ordinal))
                && gates.Distinct(StringComparer.Ordinal).Count() == gates.Count)
            .WithErrorCode("gates_invalid").WithMessage("Name the gates that were passed: L1, L2 or both.");
        RuleFor(command => command.PolicyVersion)
            .Must(value => StageValidation.IsText(value, 1, StageLimits.PolicyVersion))
            .WithErrorCode("policy_version_required").WithMessage("Give the policy version, at most 64 characters.");
        RuleFor(command => command.EndsOn)
            .Must(value => value is null || value >= StageDecision.Today(time.GetUtcNow()))
            .WithErrorCode("ends_on_invalid").WithMessage("The last day must be today or later.");
    }
}

internal sealed class ApproveStageCommandHandler(StageStore store, IBrandDirectory brands, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<ApproveStageCommand, Result>
{
    public async Task<Result> Handle(ApproveStageCommand request, CancellationToken cancellationToken)
    {
        if (Activity.Find(request.Activity) is not { } activity)
            return StageError.Unknown();
        if (request.BrandId is { } brandId && !await brands.ExistsAsync(brandId, cancellationToken))
            return StageError.BrandUnknown();
        // An approval is for one environment and period. Without them there is nothing to approve it for.
        if (recovery.Environment is not { } environment || recovery.Period is not { } period)
            return ActivityError.Unavailable();

        var state = await store.GetAsync(activity.Code, request.BrandId, cancellationToken);
        if (state.Version != request.Version)
            return StageError.Changed();

        store.Record(state, state.Approve(
            new StageApproval
            {
                Environment = environment,
                RecoveryPeriod = period,
                Gates = [.. request.Gates.Order(StringComparer.Ordinal)],
                PolicyVersion = request.PolicyVersion.Trim(),
                FounderName = request.FounderName.Trim(),
                AuthorizedOn = request.AuthorizedOn,
                EvidenceReference = request.EvidenceReference.Trim(),
                EndsOn = request.EndsOn,
                ApprovedAt = time.GetUtcNow()
            },
            store.OperatorId));
        return await store.TrySaveAsync(cancellationToken) ? Result.Success() : StageError.Changed();
    }
}

internal sealed class ApproveStageEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{StageEndpoints.Path}/{{activity}}/approve",
                async (string activity, ApproveStageCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Activity = activity }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .AsStageChange("ApproveStage", StatusCodes.Status409Conflict);
}
