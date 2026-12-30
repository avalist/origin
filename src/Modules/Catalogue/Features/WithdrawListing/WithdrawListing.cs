using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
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

namespace Origin.Modules.Catalogue.Features.WithdrawListing;

/// <summary>Ends the approval at once. The brand sees the reason. Other versions are not affected.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record ListingWithdrawal(string Reason);

internal sealed record WithdrawListingCommand(Guid BrandId, Guid ProductId, Guid RevisionId, string Reason) : ICommand<Result>;

internal sealed class WithdrawListingValidator : AbstractValidator<WithdrawListingCommand>
{
    public WithdrawListingValidator() => RuleFor(command => command.Reason).BrandReason();
}

/// <summary>Does not ask whether onboarding is allowed, so that a pause never keeps an approval in force.</summary>
internal sealed class WithdrawListingHandler(
    CatalogueDbContext context, IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<WithdrawListingCommand, Result>
{
    public async Task<Result> Handle(WithdrawListingCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var revision = await context.LockRevisionAsync(
            request.BrandId, request.ProductId, request.RevisionId, cancellationToken);
        if (revision is null)
            return ListingError.Unknown();
        var withdrawn = revision.Withdraw(request.Reason, actor.AccountId!.Value, time.GetUtcNow());
        if (withdrawn.IsFailure)
            return withdrawn;

        context.AuditByOperator("listing.withdrawn", revision, actor, time);
        context.AppendEvent(
            new ListingDecided(revision.Id, revision.Version, revision.BrandId, revision.ProductId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal static class WithdrawListingEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(ListingReviews.RevisionPath + "/withdraw",
                async (Guid brandId, Guid productId, Guid revisionId, ListingWithdrawal body, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(new WithdrawListingCommand(brandId, productId, revisionId, body.Reason),
                        cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.ListingDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("WithdrawListing")
            .WithTags("Admin");
}
