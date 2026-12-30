using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ProductImages;

/// <summary>Opens an image of a submitted version for an operator.</summary>
internal sealed record OpenReviewedImage(Guid BrandId, Guid ProductId, Guid RevisionId, Guid ImageId)
    : IQuery<Result<ImageContent>>;

internal sealed class OpenReviewedImageHandler(CatalogueDbContext context,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files)
    : IQueryHandler<OpenReviewedImage, Result<ImageContent>>
{
    public async Task<Result<ImageContent>> Handle(OpenReviewedImage request, CancellationToken cancellationToken)
    {
        var image = await context.SubmittedImagesOf(request.BrandId, request.ProductId, request.RevisionId).AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == request.ImageId, cancellationToken);
        if (image is null)
            return ImageErrors.Unknown;
        var result = await files.OpenAsync(image.ObjectKey, cancellationToken);
        return result.Map(stream => new ImageContent(stream, image.ContentType));
    }
}

internal static class OpenReviewedImageEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet(ListingReviews.RevisionPath + "/images/{imageId:guid}",
                async (Guid brandId, Guid productId, Guid revisionId, Guid imageId, HttpResponse response, ISender sender,
                        CancellationToken cancellationToken) =>
                    ProductImageEndpoints.Send(await sender.Send(
                        new OpenReviewedImage(brandId, productId, revisionId, imageId), cancellationToken), response))
            .RequirePermission(Permissions.ListingRead)
            .Produces<Stream>(200, "image/jpeg", "image/png")
            .ProducesProblems(404, 503)
            .WithName("OpenReviewedImage")
            .WithTags("Admin");
}
