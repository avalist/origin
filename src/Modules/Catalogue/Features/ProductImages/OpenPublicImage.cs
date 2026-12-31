using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ProductImages;

/// <summary>
/// Opens an image of the published version for anyone. Every refusal is the same as for an unknown image, so that an
/// address says nothing about why it stopped working.
/// </summary>
internal sealed record OpenPublicImage(Guid BrandId, Guid ProductId, Guid ImageId) : IQuery<Result<ImageContent>>;

internal sealed class OpenPublicImageHandler(CatalogueDbContext context, IActivityGate gate, IPublishedProducts products,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files)
    : IQueryHandler<OpenPublicImage, Result<ImageContent>>
{
    public async Task<Result<ImageContent>> Handle(OpenPublicImage request, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, request.BrandId, cancellationToken)).IsFailure)
            return ImageErrors.Unknown;
        // Empty if the brand does not count, or if the product is hidden or not published now.
        var published = await products.FindAsync(request.BrandId, [request.ProductId], cancellationToken);
        if (published is not [var product])
            return ImageErrors.Unknown;

        var image = await context.ImagesOf(request.BrandId, request.ProductId, product.RevisionId).AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == request.ImageId, cancellationToken);
        if (image is null)
            return ImageErrors.Unknown;
        var result = await files.OpenAsync(image.ObjectKey, cancellationToken);
        return result.Map(stream => new ImageContent(stream, image.ContentType));
    }
}

internal static class OpenPublicImageEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/brands/{brandId:guid}/products/{productId:guid}/images/{imageId:guid}",
                async (Guid brandId, Guid productId, Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                    ProductImageEndpoints.Send(await sender.Send(
                        new OpenPublicImage(brandId, productId, imageId), cancellationToken)))
            .AllowAnonymous()
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenPublicProductImage")
            .WithTags("Public");
}
