using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.DecideListing;

/// <summary>
/// <c>Decision</c> is <c>passed</c> or <c>refused</c>. Refusing needs <c>Reason</c>, which the brand sees. <c>Version</c>
/// is the one that the operator saw.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record ListingDecision(int Version, string Decision, string? Reason);

internal sealed record DecideListingCommand(
    Guid BrandId, Guid ProductId, Guid RevisionId, int Version, string Decision, string? Reason) : ICommand<Result>;

internal sealed class DecideListingValidator : AbstractValidator<DecideListingCommand>
{
    public const string Passed = "passed";
    public const string Refused = "refused";

    public DecideListingValidator()
    {
        RuleFor(command => command.Decision).Must(value => value is Passed or Refused)
            .WithErrorCode("decision_invalid").WithMessage("Choose passed or refused.");
        // Refused rather than ignored, so that nobody believes that the brand saw the note.
        When(command => command.Decision == Passed, () =>
                RuleFor(command => command.Reason).Null()
                    .WithErrorCode("reason_invalid").WithMessage("Passing has no reason."))
            .Otherwise(() => RuleFor(command => command.Reason).BrandReason());
    }
}

internal sealed class DecideListingHandler(CatalogueDbContext context, IVerifiedBrands brands, IActivityGate activities,
    IActorContext actor, RecoverySettings recovery, TimeProvider time) : ICommandHandler<DecideListingCommand, Result>
{
    public async Task<Result> Handle(DecideListingCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockLatestAsync(
            request.BrandId, request.ProductId, request.RevisionId, cancellationToken);
        if (!found.TryGetValue(out var revision))
            return found.Errors[0];

        var before = revision.Status;
        var decided = request.Decision == DecideListingValidator.Passed
            ? await PassAsync(revision, request, cancellationToken)
            : revision.Refuse(request.Version, request.Reason!, actor.AccountId!.Value, time.GetUtcNow());
        if (decided.IsFailure)
            return decided;

        if (revision.Status == RevisionStatus.Published)
        {
            await context.LoadOffersAsync(revision, cancellationToken);
            await context.RecordPublicationAsync(revision, revision.DecidedAt!.Value, recovery, time, cancellationToken);
        }
        context.AuditByOperator("listing.decided", revision, actor, time,
            new AuditChanges("status").Add("status", before, revision.Status));
        context.AppendEvent(
            new ListingDecided(revision.Id, revision.Version, revision.BrandId, revision.ProductId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result> PassAsync(
        ListingRevision revision, DecideListingCommand request, CancellationToken cancellationToken)
    {
        var ids = await context.Set<RevisionTerm>().Where(row => row.BrandId == revision.BrandId
            && row.ProductId == revision.ProductId && row.RevisionId == revision.Id)
            .Select(row => row.TermId).ToArrayAsync(cancellationToken);
        // The lock keeps a term from being retired between this check and the commit.
        var terms = await context.Terms.FromSql(
            $"SELECT * FROM catalogue.terms WHERE id = ANY({ids}) ORDER BY id FOR SHARE").ToListAsync(cancellationToken);
        var isEligible = await brands.CoversAsync(revision.BrandId, revision.Category, cancellationToken);
        return revision.Pass(request.Version, isEligible, terms, actor.AccountId!.Value, time.GetUtcNow());
    }
}

internal static class DecideListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(ListingReviews.RevisionPath + "/decide",
                async (Guid brandId, Guid productId, Guid revisionId, ListingDecision body, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(new DecideListingCommand(brandId, productId, revisionId, body.Version, body.Decision,
                        body.Reason), cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.ListingDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DecideListing")
            .WithTags("Admin");
}
