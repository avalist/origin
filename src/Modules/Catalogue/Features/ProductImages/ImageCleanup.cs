using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ProductImages;

internal sealed record ReservationExpired(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "catalogue.image_reservation_expired.v1";
    public int AggregateVersion => 1;
}

internal sealed record ImageRemoved(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "catalogue.image_removed.v1";
    public int AggregateVersion => 1;
}

internal sealed class ReservationExpiredHandler(CatalogueDbContext context, RecoverySettings recovery, TimeProvider time)
    : IEventHandler<ReservationExpired>
{
    public async Task HandleAsync(ReservationExpired integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var image = await context.Images.SingleAsync(row => row.Id == integrationEvent.AggregateId, cancellationToken);
        if (image.State is ImageState.Active or ImageState.Detached)
            return;

        // Also sweep a failed upload whose object may have arrived after its first deletion.
        // The state transition and event commit with the receipt, before any external deletion.
        image.State = ImageState.Removed;
        context.AppendEvent(new ImageRemoved(image.Id), recovery, time);
    }
}

internal sealed class ImageRemovedHandler(CatalogueDbContext context,
    [FromKeyedServices(PrivateFileExtensions.ProductImages)] IPrivateFileStore files)
    : IEventHandler<ImageRemoved>
{
    public async Task HandleAsync(ImageRemoved integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var image = await context.Images.AsNoTracking().SingleOrDefaultAsync(
            row => row.Id == integrationEvent.AggregateId && row.State == ImageState.Removed, cancellationToken)
            ?? throw new EventFailedException("image_not_removed", permanent: true);
        await delivery.EnsureLeaseAsync(cancellationToken);
        var deleted = await files.DeleteAsync(image.ObjectKey, cancellationToken);
        if (deleted.IsFailure)
            throw new EventFailedException(deleted.Errors[0].Code);
    }
}
