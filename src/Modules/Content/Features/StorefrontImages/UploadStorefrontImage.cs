using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.StorefrontImages;

/// <param name="ReadAsync">Reads the form. It is called only after the caller was allowed to upload.</param>
internal sealed record UploadStorefrontImage(Func<CancellationToken, Task<Result<PrivateFile>>> ReadAsync)
    : ICommand<Result<UploadedStorefrontImage>>;

internal sealed record UploadedStorefrontImage(Guid Id);

internal sealed class UploadStorefrontImageHandler(ContentDbContext context, StorefrontAccess access, IActorContext actor,
    IBrandContext caller, RecoverySettings recovery, TimeProvider time,
    [FromKeyedServices(PrivateFileExtensions.StorefrontImages)] IPrivateFileStore files)
    : ICommandHandler<UploadStorefrontImage, Result<UploadedStorefrontImage>>
{
    public async Task<Result<UploadedStorefrontImage>> Handle(UploadStorefrontImage request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var read = await request.ReadAsync(cancellationToken);
        if (!read.TryGetValue(out var file))
            return read.Errors[0];
        var reserved = await ReserveAsync(file, cancellationToken);
        if (!reserved.TryGetValue(out var image))
            return reserved.Errors[0];

        // A disconnect cannot strand the reservation. The worker also covers process death.
        using var deadline = new CancellationTokenSource(StorefrontImage.UploadTimeout, time);
        Result stored;
        try
        {
            stored = await files.PutAsync(image.ObjectKey, file, deadline.Token);
        }
        catch (Exception) when (deadline.IsCancellationRequested)
        {
            stored = FileErrors.Unavailable;
        }

        context.ChangeTracker.Clear();
        return await FinishAsync(image.Id, stored, CancellationToken.None);
    }

    private async Task<Result<StorefrontImage>> ReserveAsync(PrivateFile file, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockStorefrontAsync(access.BrandId, time.GetUtcNow(), cancellationToken);
        var count = await context.Images.CountAsync(row => row.BrandId == access.BrandId
            && (row.State == ImageState.Pending || row.State == ImageState.Active), cancellationToken);
        if (count >= StorefrontImage.Limit)
            return ContentError.ImageLimit();

        var image = new StorefrontImage
        {
            BrandId = access.BrandId, ContentType = file.ContentType,
            RightsConfirmedBy = actor.AccountId!.Value, RightsConfirmedAt = time.GetUtcNow()
        };
        context.Add(image);
        context.AppendEvent(new ReservationExpired(image.Id), recovery, time,
            image.RightsConfirmedAt + StorefrontImage.ReservationLifetime);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return image;
    }

    private async Task<Result<UploadedStorefrontImage>> FinishAsync(Guid id, Result stored, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockStorefrontAsync(access.BrandId, time.GetUtcNow(), cancellationToken);
        // The worker ends a reservation without the lock on the storefront.
        var image = await context.Images.FromSql(
                $"SELECT * FROM content.images WHERE brand_id = {access.BrandId} AND id = {id} FOR UPDATE")
            .SingleAsync(cancellationToken);

        Error? failure = null;
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            failure = allowed.Errors[0];
        else if (!await caller.StillHasRightAsync(BrandRights.StorefrontManage, cancellationToken))
            failure = ContentError.ScopeDenied();
        else if (stored.IsFailure)
            failure = stored.Errors[0];
        else if (image.State != ImageState.Pending
            || time.GetUtcNow() >= image.RightsConfirmedAt + StorefrontImage.ReservationLifetime)
            failure = FileErrors.Unavailable;

        if (failure is null)
        {
            image.State = ImageState.Active;
            context.AuditImage("storefront.image_added", image, actor, time);
        }
        else
        {
            // Also when the worker removed it already, because the object can have arrived after that.
            image.State = ImageState.Removed;
            context.AppendEvent(new ImageRemoved(image.Id), recovery, time);
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return failure is null ? new UploadedStorefrontImage(image.Id) : failure;
    }
}
