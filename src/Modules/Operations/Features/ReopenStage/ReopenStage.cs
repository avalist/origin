using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Features.Shared;
using Origin.Modules.Operations.Infrastructure;

namespace Origin.Modules.Operations.Features.ReopenStage;

/// <summary><c>Version</c> is the one the operator saw.</summary>
internal sealed record ReopenStageCommand(
    Guid? BrandId, int Version, string Reason, string FounderName, DateOnly AuthorizedOn, string EvidenceReference)
    : ICommand<Result>, IStageRequest, IFounderAuthorized
{
    [JsonIgnore]
    public string Activity { get; init; } = "";
}

internal sealed class ReopenStageValidator : AbstractValidator<ReopenStageCommand>
{
    public ReopenStageValidator(TimeProvider time)
    {
        this.CheckScope();
        this.CheckAuthorization(time);
        RuleFor(command => command.Reason).IsReason();
    }
}

internal sealed class ReopenStageCommandHandler(StageStore store, TimeProvider time)
    : ICommandHandler<ReopenStageCommand, Result>
{
    public async Task<Result> Handle(ReopenStageCommand request, CancellationToken cancellationToken)
    {
        if (Activity.Find(request.Activity) is not { } activity)
            return StageError.Unknown();

        var state = await store.GetAsync(activity.Code, request.BrandId, cancellationToken);
        if (state.Version != request.Version || state.Pause is null)
            return StageError.Changed();

        var authorization = new FounderAuthorization(
            request.FounderName.Trim(), request.AuthorizedOn, request.EvidenceReference.Trim());
        store.Record(state, state.Reopen(authorization, request.Reason.Trim(), store.OperatorId, time.GetUtcNow()));
        return await store.TrySaveAsync(cancellationToken) ? Result.Success() : StageError.Changed();
    }
}

internal sealed class ReopenStageEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{StageEndpoints.Path}/{{activity}}/reopen",
                async (string activity, ReopenStageCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Activity = activity }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .AsStageChange("ReopenStage", StatusCodes.Status409Conflict);
}
