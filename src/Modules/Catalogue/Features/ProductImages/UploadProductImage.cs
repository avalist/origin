using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ProductImages;

internal sealed record ImageChange(Guid ImageId, int Version, Guid? CoverImageId);
internal sealed record ImageUpload(int Version, PrivateFile Content);
internal sealed record UploadProductImage(Guid Id, Func<CancellationToken, Task<Result<ImageUpload>>> ReadAsync)
    : ICommand<Result<ImageChange>>;

internal sealed class UploadProductImageHandler(CatalogueDbContext context, ProductAccess access,
    IActorContext actor, IBrandContext caller, RecoverySettings recovery, TimeProvider time,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files)
    : ICommandHandler<UploadProductImage, Result<ImageChange>>
{
    public async Task<Result<ImageChange>> Handle(UploadProductImage request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.Id, cancellationToken);
        if (found.IsFailure)
            return found.Errors[0];
        var read = await request.ReadAsync(cancellationToken);
        if (!read.TryGetValue(out var upload))
            return read.Errors[0];

        context.ChangeTracker.Clear();
        var reserved = await ReserveAsync(request.Id, upload, cancellationToken);
        if (!reserved.TryGetValue(out var image))
            return reserved.Errors[0];

        // A disconnect cannot strand the reservation. The worker also covers process death.
        using var deadline = new CancellationTokenSource(ProductImage.UploadTimeout, time);
        Result stored;
        try
        {
            stored = await files.PutAsync(image.ObjectKey, upload.Content, deadline.Token);
        }
        catch (Exception) when (deadline.IsCancellationRequested)
        {
            stored = FileErrors.Unavailable;
        }
        context.ChangeTracker.Clear();
        return await FinishAsync(image, upload.Version, stored, CancellationToken.None);
    }

    private static readonly Expression<Func<ProductImage, bool>> InUse =
        row => row.State == ImageState.Pending || row.State == ImageState.Active;

    private IQueryable<ProductImage> Images(Guid id) =>
        context.Images.Where(row => row.BrandId == access.BrandId && row.ProductId == id);

    private async Task<Result<ProductImage>> ReserveAsync(Guid id, ImageUpload upload, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(id, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != upload.Version)
            return ImageErrors.Changed;
        if (await Images(id).CountAsync(InUse, cancellationToken) >= ProductImage.Limit)
            return ImageErrors.Limit;

        var image = new ProductImage
        {
            BrandId = access.BrandId, ProductId = id, ContentType = upload.Content.ContentType,
            RightsConfirmedBy = actor.AccountId!.Value, RightsConfirmedAt = time.GetUtcNow()
        };
        context.Images.Add(image);
        context.AppendEvent(new ReservationExpired(image.Id), recovery, time,
            image.RightsConfirmedAt + ProductImage.ReservationLifetime);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return image;
    }

    private async Task<Result<ImageChange>> FinishAsync(ProductImage reservation, int version, Result stored,
        CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(reservation.ProductId, cancellationToken);
        var image = await context.Images.FromSql($"""
            SELECT * FROM catalogue.images WHERE brand_id = {access.BrandId}
            AND product_id = {reservation.ProductId} AND id = {reservation.Id} FOR UPDATE
            """).SingleAsync(cancellationToken);

        Error? failure = null;
        if (!found.TryGetValue(out var draft))
            failure = found.Errors[0];
        else if (!await caller.StillHasRightAsync(BrandRights.ProductsManage, cancellationToken))
            failure = ProductAccess.Forbidden();
        else if (stored.IsFailure)
            failure = stored.Errors[0];
        else if (image.State != ImageState.Pending || draft.Version != version
            || time.GetUtcNow() >= image.RightsConfirmedAt + ProductImage.ReservationLifetime)
            failure = ImageErrors.Changed;
        else if (await Images(image.ProductId).CountAsync(InUse, cancellationToken)
                 > ProductImage.Limit)
            failure = ImageErrors.Limit;

        if (failure is not null)
        {
            image.State = ImageState.Removed;
            context.AppendEvent(new ImageRemoved(image.Id), recovery, time);
            await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return failure;
        }

        image.Position = await Images(image.ProductId).CountAsync(row => row.State == ImageState.Active, cancellationToken);
        image.State = ImageState.Active;
        draft!.CoverImageId ??= image.Id;
        access.Record(draft, "product.image_attached");
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new ImageChange(image.Id, draft.Version, draft.CoverImageId);
    }
}
