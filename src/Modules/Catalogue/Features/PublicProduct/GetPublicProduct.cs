using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Marketing;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Features.Shared;

namespace Origin.Modules.Catalogue.Features.PublicProduct;

/// <summary>The product page for anyone. Each answer counts as one view.</summary>
internal sealed record GetPublicProductQuery(string Slug, Guid ProductId) : IQuery<Result<PublicProductResponse>>;

/// <param name="StorefrontShown">Whether the page of the shop can be opened. This page works without it.</param>
/// <param name="Channels">The one added first comes first. Empty unless at least one size is available.</param>
internal sealed record PublicProductResponse(Guid BrandId, string Slug, PublicSeller Seller, bool StorefrontShown,
    PublicProductFacts Product, IReadOnlyList<PublicProductSize> Sizes, IReadOnlyList<PublicChannelLink> Channels);

/// <summary>From the published version. Every label is the one at the time of that version.</summary>
/// <param name="PrimaryTaste">The code of the taste, such as <c>bright</c>.</param>
/// <param name="Attributes">The facts that the category has and the brand filled in.</param>
/// <param name="ImageIds">In the order of the brand, with the cover among them.</param>
internal sealed record PublicProductFacts(Guid Id, string Title, string Category, string PrimaryTaste,
    string PrimaryTasteLabel, IReadOnlyList<string> OtherTastes, IReadOnlyList<string> Tags, string Description,
    string? Notes, string? Claims, IReadOnlyList<PublicProductAttribute> Attributes, int? CacaoPercentage,
    IReadOnlyList<Guid> ImageIds, Guid CoverImageId)
{
    public static PublicProductFacts From(Guid productId, ShownProduct shown)
    {
        var content = shown.Content;
        return new(productId, content.Title, content.Category, shown.PrimaryTaste, shown.LabelOf(content.PrimaryTaste),
            [.. content.Terms.Where(term => term.Field == "taste" && term.Id != content.PrimaryTaste).Select(term => term.Label)],
            [.. content.Terms.Where(term => term.Field == "tag").Select(term => term.Label)],
            content.Description, content.Notes, content.Claims,
            [
                .. from attribute in content.Attributes.Terms(content.Category)
                let id = attribute.Id
                where id.HasValue
                select new PublicProductAttribute(attribute.Field, shown.LabelOf(id.GetValueOrDefault()))
            ],
            content.Attributes.CacaoPercentage, content.ImageIds, content.CoverImageId);
    }
}

/// <param name="Field">Such as <c>origin</c>, <c>process</c> or <c>roast</c>.</param>
internal sealed record PublicProductAttribute(string Field, string Label);

/// <summary><c>PriceThb</c> and <c>Availability</c> are the ones that count now. The rest is from the published version.</summary>
/// <param name="Format">The label.</param>
/// <param name="Grind">The label, or null if the size has none.</param>
internal sealed record PublicProductSize(
    Guid Id, int Grams, string Format, string? Grind, string PriceThb, string Availability);

internal sealed class GetPublicProductHandler(
    IShopAddresses addresses, PublicProducts products, IPublicStorefronts storefronts, IConsumerContext consumers,
    IMarketingCounts counts)
    : IQueryHandler<GetPublicProductQuery, Result<PublicProductResponse>>
{
    public async Task<Result<PublicProductResponse>> Handle(
        GetPublicProductQuery request, CancellationToken cancellationToken)
    {
        if (await addresses.FindBrandAsync(request.Slug, cancellationToken) is not { } brandId
            || await products.FindAsync(brandId, request.ProductId, cancellationToken) is not { } shown)
            return PublicPageError.Unknown();

        var response = new PublicProductResponse(brandId, request.Slug, PublicSeller.From(shown.Brand),
            await storefronts.IsShownAsync(brandId, cancellationToken),
            PublicProductFacts.From(request.ProductId, shown),
            [
                .. shown.Content.Variants.Select(size => new PublicProductSize(size.Id, size.Grams,
                    shown.LabelOf(size.Format), size.Grind is { } grind ? shown.LabelOf(grind) : null, size.LivePriceThb, size.LiveAvailability))
            ],
            [.. shown.Channels.Select(PublicChannelLink.From)]);
        await counts.ViewedAsync(brandId, request.ProductId, await consumers.FindIdAsync(cancellationToken));
        return response;
    }
}

internal static class GetPublicProductEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/shops/{slug}/products/{productId:guid}",
                async (string slug, Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new GetPublicProductQuery(slug, productId), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .AllowAnonymous()
            .Produces<PublicProductResponse>()
            .ProducesProblems(StatusCodes.Status404NotFound)
            .WithName("GetPublicProduct")
            .WithTags("Public");
}
