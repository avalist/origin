using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Content.Features.Shared;

namespace Origin.Modules.Content.Features.StorefrontChoices;

/// <summary>The products that a block can name now.</summary>
internal sealed record ListStorefrontProducts(int Offset, int Limit) : IQuery<Result<IReadOnlyList<PublishedProduct>>>;

internal sealed class ListStorefrontProductsValidator : AbstractValidator<ListStorefrontProducts>
{
    public ListStorefrontProductsValidator()
    {
        RuleFor(row => row.Offset).GreaterThanOrEqualTo(0).WithErrorCode("offset_invalid").WithMessage("Use a nonnegative offset.");
        RuleFor(row => row.Limit).InclusiveBetween(1, 100).WithErrorCode("limit_invalid").WithMessage("Request 1 to 100 products.");
    }
}

internal sealed class ListStorefrontProductsHandler(StorefrontAccess access, IPublishedProducts products)
    : IQueryHandler<ListStorefrontProducts, Result<IReadOnlyList<PublishedProduct>>>
{
    public async Task<Result<IReadOnlyList<PublishedProduct>>> Handle(
        ListStorefrontProducts request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        return allowed.IsFailure
            ? allowed.Errors[0]
            : Result<IReadOnlyList<PublishedProduct>>.Success(
                await products.ListAsync(access.BrandId, request.Offset, request.Limit, cancellationToken));
    }
}

internal sealed record OpenStorefrontProductCover(Guid ProductId) : IQuery<Result<PublishedProductCover>>;

internal sealed class OpenStorefrontProductCoverHandler(StorefrontAccess access, IPublishedProducts products)
    : IQueryHandler<OpenStorefrontProductCover, Result<PublishedProductCover>>
{
    public async Task<Result<PublishedProductCover>> Handle(
        OpenStorefrontProductCover request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        return allowed.IsFailure
            ? allowed.Errors[0]
            : await products.OpenCoverAsync(access.BrandId, request.ProductId, cancellationToken);
    }
}

/// <summary>The channels that a block can name now.</summary>
internal sealed record ListStorefrontChannels : IQuery<Result<IReadOnlyList<PublicBrandChannel>>>;

internal sealed class ListStorefrontChannelsHandler(StorefrontAccess access)
    : IQueryHandler<ListStorefrontChannels, Result<IReadOnlyList<PublicBrandChannel>>>
{
    public async Task<Result<IReadOnlyList<PublicBrandChannel>>> Handle(
        ListStorefrontChannels request, CancellationToken cancellationToken) =>
        (await access.CheckAsync(cancellationToken)).Map(brand => brand.Facts.Channels);
}

internal static class StorefrontChoiceEndpoints
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/products", async (int? offset, int? limit, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListStorefrontProducts(offset ?? 0, limit ?? 20), cancellationToken))
                    .ToHttpResult(products => TypedResults.Ok(products)))
            .Produces<IReadOnlyList<PublishedProduct>>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListStorefrontProducts").WithTags("Brand");

        endpoints.MapGet("/products/{productId:guid}/cover",
                async (Guid productId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new OpenStorefrontProductCover(productId), cancellationToken))
                        .ToHttpResult(cover => PrivateFileHttp.Image(cover.Content, cover.ContentType)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenStorefrontProductCover").WithTags("Brand");

        endpoints.MapGet("/channels", async (ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListStorefrontChannels(), cancellationToken))
                    .ToHttpResult(channels => TypedResults.Ok(channels)))
            .Produces<IReadOnlyList<PublicBrandChannel>>()
            .WithName("ListStorefrontChannels").WithTags("Brand");
    }
}
