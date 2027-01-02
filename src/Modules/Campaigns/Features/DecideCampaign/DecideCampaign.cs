using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Campaigns.Domain;
using Origin.Modules.Campaigns.Features.ReviewCampaign;
using Origin.Modules.Campaigns.Features.Shared;
using Origin.Modules.Campaigns.Infrastructure;

namespace Origin.Modules.Campaigns.Features.DecideCampaign;

/// <summary>A product with the version that the operator saw.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record SeenProduct([property: JsonRequired] Guid Id, [property: JsonRequired] Guid RevisionId);

/// <summary>
/// <c>Version</c> is the one that the operator saw. <c>Decision</c> is <c>approved</c>, <c>returned</c> or <c>refused</c> for
/// a waiting request. An approved campaign that is not over can be <c>stopped</c> for good, or <c>approved</c> again once a
/// product has another version. An approval needs <c>Products</c> and has no reason. The others need <c>Reason</c>, which
/// the owner reads. To approve a request for a season, <c>SeasonVersion</c> is the version of the season that the operator
/// saw.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record CampaignDecisionInput(
    [property: JsonRequired] int Version, [property: JsonRequired] string Decision, string? Reason = null,
    SeenProduct[]? Products = null, int? SeasonVersion = null);

internal sealed record DecideCampaignCommand(
    Guid BrandId, Guid Id, int Version, string Decision, string? Reason, SeenProduct[]? Products, int? SeasonVersion)
    : ICommand<Result>;

internal sealed class DecideCampaignValidator : AbstractValidator<DecideCampaignCommand>
{
    public DecideCampaignValidator()
    {
        RuleFor(command => command.Decision)
            .Must(value => value is CampaignStatus.Approved or CampaignStatus.Returned or CampaignStatus.Refused
                or CampaignStatus.Stopped)
            .WithErrorCode("decision_invalid").WithMessage("Choose approved, returned, refused or stopped.");
        When(command => command.Decision == CampaignStatus.Approved, () =>
            {
                // Refused rather than ignored, so that nobody believes that the owner saw the note.
                RuleFor(command => command.Reason).Null()
                    .WithErrorCode("reason_invalid").WithMessage("An approval has no reason.");
                RuleFor(command => command.Products).Must(AreDistinct)
                    .WithErrorCode("decision_invalid").WithMessage("Name each product once, with the version that you saw.");
            })
            .Otherwise(() => RuleFor(command => command.Reason).Must(IsReason)
                .WithErrorCode("reason_invalid")
                .WithMessage($"Give a reason of {CampaignDecision.ShortestReason} to {CampaignDecision.LongestReason} characters."));
    }

    private static bool AreDistinct(SeenProduct[]? products) =>
        products is not null && products.All(product => product is not null)
        && products.Select(product => product.Id).Distinct().Count() == products.Length;

    /// <summary>Can have several lines. PostgreSQL cannot store a null character.</summary>
    private static bool IsReason(string? value) =>
        value?.Trim().Length is >= CampaignDecision.ShortestReason and <= CampaignDecision.LongestReason
        && !value.Any(character => char.IsControl(character) && character is not ('\r' or '\n'));
}

/// <summary>While campaigns are off, everything but an approval works.</summary>
internal sealed class DecideCampaignHandler(CampaignsDbContext context, ShownParts parts, IActivityGate gate,
    IActorContext actor, RecoverySettings recovery, TimeProvider time) : ICommandHandler<DecideCampaignCommand, Result>
{
    public async Task<Result> Handle(DecideCampaignCommand request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        ShownCampaign? shown = null;
        Guid? seasonId = null;
        if (request.Decision == CampaignStatus.Approved)
        {
            var open = await gate.CheckAsync(Activity.Campaigns, request.BrandId, cancellationToken);
            if (open.IsFailure)
                return open;
            // Asked before the lock, like sending. The version says that the content is still the same under the lock.
            if (await context.ReadSentAsync(request.BrandId, request.Id, cancellationToken) is not { } copy)
                return CampaignError.Unknown();
            if (copy.CheckDecide(request.Version, request.Decision, now) is { } early)
                return early;
            seasonId = copy.SeasonId;
            if (seasonId is not null && request.SeasonVersion is null)
                return Error.Validation("decision_invalid", "Name the version of the season that you saw.", "seasonVersion");
            shown = await parts.FindAsync(request.BrandId, copy.ReadContent(), cancellationToken);
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Always before the campaign, and counted once it is locked, so that approvals for the last place count each other.
        var season = seasonId is { } joined && await context.LockSeasonAsync(joined, cancellationToken) is { } locked
            ? await context.CountAsync(locked, cancellationToken)
            : null;
        if (await context.LockAsync(request.BrandId, request.Id, cancellationToken) is not { FirstSentAt: not null } campaign)
            return CampaignError.Unknown();
        if (campaign.CheckDecide(request.Version, request.Decision, now) is { } refusal)
            return refusal;

        var before = campaign.Status;
        var operatorId = actor.AccountId!.Value;
        CampaignDecision decision;
        if (shown is null)
        {
            decision = campaign.Decline(request.Decision, request.Reason!, operatorId, now);
        }
        else
        {
            if (season is not null && season.Season.Version != request.SeasonVersion)
                return CampaignError.Changed();
            if (shown.Products.Any(product => !request.Products!.Contains(new SeenProduct(product.Id, product.RevisionId))))
                return CampaignError.Changed();
            var problems = CampaignProblem.Find(campaign, season, shown, now);
            // A new version is the reason to approve again, and never in the way of it.
            if (problems.Any(problem => problem.Code is not (CampaignProblem.ProductChanged or CampaignProblem.SeasonFull)))
                return CampaignError.NotShowable();
            if (problems.Any(problem => problem.Code == CampaignProblem.SeasonFull))
                return SeasonError.Full();
            if (before == CampaignStatus.Approved && problems.Count == 0)
                return CampaignError.StateInvalid();
            decision = campaign.Approve(
                [.. shown.Products.Select(row => new ApprovedProduct(row.Id, row.RevisionId, row.Category, row.Taste))],
                season?.Season, operatorId, now);
        }

        context.Add(decision);
        context.AuditCampaign("campaign.decided", new AuditActor("operator", operatorId.ToString()), campaign, before, time,
            decision.Reason);
        context.AppendEvent(new CampaignDecided(campaign.Id, campaign.Version, campaign.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class DecideCampaignEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(ReviewCampaignEndpoints.Path + "/decide",
                async (Guid brandId, Guid id, CampaignDecisionInput body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new DecideCampaignCommand(brandId, id, body.Version, body.Decision, body.Reason,
                        body.Products, body.SeasonVersion), cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DecideCampaign")
            .WithTags("Admin");
}
