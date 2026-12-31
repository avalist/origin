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
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Features.StorefrontImages;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.PublishedStorefront;

/// <summary>Opens an image that the acknowledged version uses, for an operator.</summary>
internal sealed record OpenPublishedImage(Guid BrandId, Guid ImageId) : IQuery<Result<StorefrontImageContent>>;

internal sealed class OpenPublishedImageHandler(StorefrontReader reader, PublishedImages images)
    : IQueryHandler<OpenPublishedImage, Result<StorefrontImageContent>>
{
    public async Task<Result<StorefrontImageContent>> Handle(OpenPublishedImage request, CancellationToken cancellationToken)
    {
        var read = await reader.ReadAcknowledgedAsync(request.BrandId, cancellationToken);
        return read.TryGetValue(out var storefront)
            ? await images.OpenAsync(request.BrandId, storefront.Content, request.ImageId, cancellationToken)
            : read.Errors[0];
    }
}

/// <summary>
/// Opens an image that the acknowledged version shows, for anyone. Every refusal is the same as for an unknown image,
/// so that an address says nothing about why it stopped working.
/// </summary>
internal sealed record OpenPublicStorefrontImage(Guid BrandId, Guid ImageId) : IQuery<Result<StorefrontImageContent>>;

internal sealed class OpenPublicStorefrontImageHandler(IActivityGate gate, IVerifiedBrands brands,
    IRestrictions restrictions, StorefrontReader reader, PublishedImages images)
    : IQueryHandler<OpenPublicStorefrontImage, Result<StorefrontImageContent>>
{
    public async Task<Result<StorefrontImageContent>> Handle(
        OpenPublicStorefrontImage request, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, request.BrandId, cancellationToken)).IsFailure
            || await brands.FindAsync(request.BrandId, cancellationToken) is null
            || (await restrictions.FindAsync(request.BrandId, cancellationToken)).HidesStorefront)
            return ContentError.ImageUnknown();

        var read = await reader.ReadAcknowledgedAsync(request.BrandId, cancellationToken);
        return read.TryGetValue(out var storefront)
            ? await images.OpenAsync(request.BrandId, storefront.Content.Shown(), request.ImageId, cancellationToken)
            : ContentError.ImageUnknown();
    }
}

/// <summary>Opens the images of recorded content. The caller decides who may see the content.</summary>
internal sealed class PublishedImages(ContentDbContext context,
    [FromKeyedServices(PrivateFileExtensions.StorefrontImages)] IPrivateFileStore files)
{
    /// <summary>Fails with <c>image_unknown</c> unless this content uses the image.</summary>
    public async Task<Result<StorefrontImageContent>> OpenAsync(
        Guid brandId, StorefrontContent content, Guid imageId, CancellationToken cancellationToken)
    {
        if (!content.ImageUses().Any(use => use.Id == imageId))
            return ContentError.ImageUnknown();
        // The brand can have taken the image out of its library since.
        var image = await context.Images.AsNoTracking().SingleOrDefaultAsync(row => row.BrandId == brandId
            && row.Id == imageId && (row.State == ImageState.Active || row.State == ImageState.Detached), cancellationToken);
        if (image is null)
            return ContentError.ImageUnknown();
        var opened = await files.OpenAsync(image.ObjectKey, cancellationToken);
        return opened.Map(stream => new StorefrontImageContent(stream, image.ContentType));
    }
}

internal static class OpenPublishedImageEndpoints
{
    public static void MapAdminEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/images/{imageId:guid}",
                async (Guid id, Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                    StorefrontImageEndpoints.Send(await sender.Send(new OpenPublishedImage(id, imageId), cancellationToken)))
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenPublishedStorefrontImage")
            .WithTags("Admin");

    public static void MapPublicEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/public/brands/{brandId:guid}/storefront/images/{imageId:guid}",
                async (Guid brandId, Guid imageId, ISender sender, CancellationToken cancellationToken) =>
                    StorefrontImageEndpoints.Send(
                        await sender.Send(new OpenPublicStorefrontImage(brandId, imageId), cancellationToken)))
            .AllowAnonymous()
            .Produces<Stream>(StatusCodes.Status200OK, "image/jpeg", "image/png")
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenPublicStorefrontImage")
            .WithTags("Public");
}
