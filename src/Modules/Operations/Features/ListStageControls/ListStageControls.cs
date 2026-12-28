using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Operations.Domain;
using Origin.Modules.Operations.Features.Shared;
using Origin.Modules.Operations.Infrastructure;
using Origin.Modules.Operations.Infrastructure.Persistence;

namespace Origin.Modules.Operations.Features.ListStageControls;

internal sealed record ListStageControlsQuery : IQuery<Result<StageControlsResponse>>;

/// <summary>
/// <c>RecoveryHold</c> is <c>off</c>, <c>on</c>, <c>except_case_access</c> or <c>invalid</c>. Environment and period
/// are null if they are not set correctly.
/// </summary>
internal sealed record StageControlsResponse(
    string? Environment, string? RecoveryPeriod, string RecoveryHold, IReadOnlyList<ActivityControlResponse> Activities);

/// <summary>
/// <c>Status</c> is <c>not_approved</c>, <c>approved</c>, <c>paused</c>, <c>expired</c> or <c>revoked</c>, and
/// ignores the recovery hold. <c>DenialReason</c> is what the check says now, or null if it allows the activity.
/// </summary>
internal sealed record ActivityControlResponse(
    string Activity, bool HasBrandScope, bool IsCaseAccess, string Status, string? DenialReason, int Version,
    ApprovalResponse? Approval, PauseResponse? Pause, IReadOnlyList<BrandControlResponse> Brands);

internal sealed record BrandControlResponse(
    Guid BrandId, string? BrandName, string Status, string? DenialReason, int Version, ApprovalResponse? Approval, PauseResponse? Pause);

internal sealed record ApprovalResponse(
    string Environment, string RecoveryPeriod, IReadOnlyList<string> Gates, string PolicyVersion, string FounderName,
    DateOnly AuthorizedOn, string EvidenceReference, DateOnly? EndsOn, DateTimeOffset ApprovedAt, DateTimeOffset? RevokedAt);

internal sealed record PauseResponse(string Reason, string? AlternateChannel, DateTimeOffset PausedAt);

internal sealed class ListStageControlsQueryHandler(
    OperationsDbContext context, IBrandDirectory brandDirectory, RecoverySettings recovery, TimeProvider time)
    : IQueryHandler<ListStageControlsQuery, Result<StageControlsResponse>>
{
    public async Task<Result<StageControlsResponse>> Handle(
        ListStageControlsQuery request, CancellationToken cancellationToken)
    {
        var states = (await context.StageStates.AsNoTracking().ToListAsync(cancellationToken)).ToLookup(row => row.Activity);
        var names = await brandDirectory.FindNamesAsync(
            [.. states.SelectMany(rows => rows).Select(row => row.BrandId).OfType<Guid>().Distinct()], cancellationToken);
        var today = StageDecision.Today(time.GetUtcNow());
        var hold = recovery.Hold switch
        {
            RecoveryHold.Off => "off",
            RecoveryHold.On => "on",
            RecoveryHold.ExceptCaseAccess => "except_case_access",
            _ => "invalid"
        };
        return new StageControlsResponse(recovery.Environment, recovery.Period, hold,
            [.. Activity.All.Select(activity => ToResponse(activity, [.. states[activity.Code]], names, today))]);
    }

    private ActivityControlResponse ToResponse(
        Activity activity, List<StageState> states, IReadOnlyDictionary<Guid, string> names, DateOnly today)
    {
        var whole = states.Find(row => row.BrandId is null);
        return new ActivityControlResponse(
            activity.Code, activity.HasBrandScope, activity.IsCaseAccess,
            Status(StageDecision.EvaluateState(whole, null, recovery, today)),
            StageDecision.Evaluate(activity, whole, null, recovery, today)?.Label(),
            whole?.Version ?? 0, ToResponse(whole?.Approval), ToResponse(whole?.Pause),
            [
                .. states.Where(row => row.BrandId is not null).OrderBy(row => row.BrandId).Select(brand =>
                    new BrandControlResponse(
                        brand.BrandId!.Value,
                        names.GetValueOrDefault(brand.BrandId.Value),
                        Status(StageDecision.EvaluateState(whole, brand, recovery, today)),
                        StageDecision.Evaluate(activity, whole, brand, recovery, today)?.Label(),
                        brand.Version, ToResponse(brand.Approval), ToResponse(brand.Pause)))
            ]);
    }

    private static string Status(StageDenial? denial) => denial switch
    {
        null => "approved",
        StageDenial.Paused or StageDenial.BrandPaused => "paused",
        StageDenial.Expired => "expired",
        StageDenial.Revoked => "revoked",
        _ => "not_approved"
    };

    private static ApprovalResponse? ToResponse(StageApproval? approval) => approval is null ? null : new ApprovalResponse(
        approval.Environment, approval.RecoveryPeriod, approval.Gates, approval.PolicyVersion, approval.FounderName,
        approval.AuthorizedOn, approval.EvidenceReference, approval.EndsOn, approval.ApprovedAt, approval.RevokedAt);

    private static PauseResponse? ToResponse(StagePause? pause) =>
        pause is null ? null : new PauseResponse(pause.Reason, pause.AlternateChannel, pause.PausedAt);
}

internal sealed class ListStageControlsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(StageEndpoints.Path, async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListStageControlsQuery(), cancellationToken))
                    .ToHttpResult(controls => TypedResults.Ok(controls)))
            .RequirePermission(Permissions.StageRead)
            .Produces<StageControlsResponse>()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("ListStageControls")
            .WithTags("Admin");
}
