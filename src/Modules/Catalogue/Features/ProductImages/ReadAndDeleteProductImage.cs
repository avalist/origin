using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ProductImages;

internal static class ImageErrors
{
    public static readonly Error Unknown = Error.NotFound("image_unknown", "This image was not found.");
    public static readonly Error Changed = Error.Conflict("product_changed", "Reload the draft before editing again.");
    public static readonly Error Limit = Error.Validation("image_limit", "A draft can have up to ten images.", "file");
}

internal sealed record OpenImage(Guid Id, Guid ImageId) : IQuery<Result<ImageContent>>;
internal sealed record ImageContent(Stream Content, string ContentType);

internal sealed class OpenImageHandler(CatalogueDbContext context, ProductAccess access,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files)
    : IQueryHandler<OpenImage, Result<ImageContent>>
{
    public async Task<Result<ImageContent>> Handle(OpenImage request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.Id, cancellationToken);
        if (found.IsFailure)
            return found.Errors[0];
        var image = await context.Images.AsNoTracking().SingleOrDefaultAsync(row => row.BrandId == access.BrandId
            && row.ProductId == request.Id && row.Id == request.ImageId && row.State == ImageState.Active, cancellationToken);
        if (image is null)
            return ImageErrors.Unknown;
        var result = await files.OpenAsync(image.ObjectKey, cancellationToken);
        return result.Map(stream => new ImageContent(stream, image.ContentType));
    }
}

internal sealed record DeleteImage(Guid Id, Guid ImageId, int Version) : ICommand<Result<ImageChange>>;

internal sealed class DeleteImageHandler(CatalogueDbContext context, ProductAccess access, RecoverySettings recovery,
    TimeProvider time) : ICommandHandler<DeleteImage, Result<ImageChange>>
{
    public async Task<Result<ImageChange>> Handle(DeleteImage request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindAsync(request.Id, cancellationToken, forUpdate: true);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        var images = await context.Images.Where(row => row.BrandId == access.BrandId && row.ProductId == request.Id
            && row.State == ImageState.Active).OrderBy(row => row.Position).ToListAsync(cancellationToken);
        var image = images.SingleOrDefault(row => row.Id == request.ImageId);
        if (image is null)
            return ImageErrors.Unknown;
        if (draft.Version != request.Version)
            return ImageErrors.Changed;
        image.State = ImageState.Removed;
        images.Remove(image);
        for (var i = 0; i < images.Count; i++)
            images[i].Position = i;
        if (draft.CoverImageId == image.Id)
            draft.CoverImageId = images.FirstOrDefault()?.Id;
        access.Record(draft, "product.image_removed");
        context.AppendEvent(new ImageRemoved(image.Id), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ImageChange(image.Id, draft.Version, draft.CoverImageId);
    }
}
