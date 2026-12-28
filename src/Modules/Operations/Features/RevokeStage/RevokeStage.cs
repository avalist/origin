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

namespace Origin.Modules.Operations.Features.RevokeStage;

/// <summary><c>Version</c> is the one the operator saw.</summary>
internal sealed record RevokeStageCommand(Guid? BrandId, int Version, string Reason) : ICommand<Result>, IStageRequest
{
    [JsonIgnore]
    public string Activity { get; init; } = "";
}

internal sealed class RevokeStageValidator : AbstractValidator<RevokeStageCommand>
{
    public RevokeStageValidator()
    {
        this.CheckScope();
        RuleFor(command => command.Reason).IsReason();
    }
}

internal sealed class RevokeStageCommandHandler(StageStore store, TimeProvider time)
    : ICommandHandler<RevokeStageCommand, Result>
{
    public async Task<Result> Handle(RevokeStageCommand request, CancellationToken cancellationToken)
    {
        if (Activity.Find(request.Activity) is not { } activity)
            return StageError.Unknown();

        var state = await store.GetAsync(activity.Code, request.BrandId, cancellationToken);
        if (state.Version != request.Version || !state.HasLiveApproval)
            return StageError.Changed();

        // Revoking the whole activity also ends the approvals of its brands.
        List<StageState> revoked = [state];
        if (request.BrandId is null)
            revoked.AddRange((await store.BrandsAsync(activity.Code, cancellationToken)).Where(brand => brand.HasLiveApproval));

        var now = time.GetUtcNow();
        foreach (var item in revoked)
            store.Record(item, item.Revoke(request.Reason.Trim(), store.OperatorId, now));
        return await store.TrySaveAsync(cancellationToken) ? Result.Success() : StageError.Changed();
    }
}

internal sealed class RevokeStageEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{StageEndpoints.Path}/{{activity}}/revoke",
                async (string activity, RevokeStageCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Activity = activity }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .AsStageChange("RevokeStage", StatusCodes.Status409Conflict);
}
