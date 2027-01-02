using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ChangeOffers;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record OfferInput([property: JsonRequired] Guid Id, [property: JsonRequired] string PriceThb,
    [property: JsonRequired] string Availability);

/// <summary>
/// <c>OffersVersion</c> is the one that the person saw. <c>Variants</c> has every variant of the version once.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record OffersReplacement(
    [property: JsonRequired] int OffersVersion, [property: JsonRequired] OfferInput[] Variants);

internal sealed record OfferResponse(Guid Id, string PriceThb, string Availability);

/// <summary>The live values after the change.</summary>
internal sealed record OffersResponse(int OffersVersion, OfferResponse[] Variants);

internal sealed record ChangeOffersCommand(Guid ProductId, Guid RevisionId, OffersReplacement Offers)
    : ICommand<Result<OffersResponse>>;

internal sealed class ChangeOffersValidator : AbstractValidator<ChangeOffersCommand>
{
    public ChangeOffersValidator()
    {
        const string message = "Send every variant of the version once.";
        RuleFor(row => row.Offers.Variants).NotNull().OverridePropertyName("Variants")
            .WithErrorCode("offers_invalid").WithMessage(message);
        RuleForEach(row => row.Offers.Variants)
            .NotNull().OverridePropertyName("Variants").WithErrorCode("offers_invalid").WithMessage(message)
            .ChildRules(variant =>
            {
                variant.RuleFor(row => row.PriceThb).Must(price => Thb.ToSatang(price).HasValue)
                    .WithErrorCode("price_invalid").WithMessage("Enter a positive THB amount with at most two decimal places.");
                variant.RuleFor(row => row.Availability).Must(ProductVariant.IsAvailability)
                    .WithErrorCode("availability_invalid").WithMessage("Choose a valid availability.");
            });
    }
}

/// <summary>
/// Changes live values at once and without a review. An operator's action or an inactive brand does not stop it, and it
/// ends neither.
/// </summary>
internal sealed class ChangeOffersHandler(CatalogueDbContext context, ProductAccess access, TimeProvider time)
    : ICommandHandler<ChangeOffersCommand, Result<OffersResponse>>
{
    public async Task<Result<OffersResponse>> Handle(ChangeOffersCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(request.ProductId, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        var latest = await context.LockLatestAsync(access.BrandId, request.ProductId, request.RevisionId, cancellationToken);
        if (!latest.TryGetValue(out var revision))
            return latest.Errors[0];
        await context.Entry(draft).Collection(row => row.Variants).LoadAsync(cancellationToken);
        await context.LoadOffersAsync(revision, cancellationToken);

        var offers = request.Offers.Variants
            .Select(row => new Offer(row.Id, Thb.ToSatang(row.PriceThb)!.Value, row.Availability)).ToArray();
        var now = time.GetUtcNow();
        var changed = revision.ChangeOffers(request.Offers.OffersVersion, offers, draft, now);
        if (!changed.TryGetValue(out var changes))
            return changed.Errors[0];
        var product = await context.Products.SingleAsync(
            row => row.BrandId == revision.BrandId && row.Id == revision.ProductId, cancellationToken);
        await context.RecordSaleAsync(product, revision, now, cancellationToken);

        // These records are the price history, so each holds both values, also if only one of them changed.
        foreach (var (before, after) in changes)
        {
            access.Audit("listing.offer_changed", new("listing", revision.Id.ToString()),
                new AuditChanges("variant", "price", "availability")
                    .Add("variant", null, after.VariantId.ToString())
                    .Add("price", Thb.Format(before.Satang), Thb.Format(after.Satang))
                    .Add("availability", before.Availability, after.Availability));
        }
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new OffersResponse(revision.OffersVersion, [.. revision.Variants.OrderBy(row => row.Id)
            .Select(row => new OfferResponse(row.Id, Thb.Format(row.LiveSatang), row.LiveAvailability))]);
    }
}

internal static class ChangeOffersEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/{id:guid}/revisions/{revisionId:guid}/offers",
                async (Guid id, Guid revisionId, OffersReplacement body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new ChangeOffersCommand(id, revisionId, body), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .Produces<OffersResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ChangeListingOffers")
            .WithTags("Brand");
}
