using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Outbox;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.DeleteEvidence;

/// <summary>Holds only the ID of the file.</summary>
internal sealed record EvidenceRemoved(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "seller.evidence_removed.v1";

    public int AggregateVersion => 1;
}

/// <summary>Deletes the object of a removed file. Repeating it is safe, because a missing object counts as deleted.</summary>
internal sealed class EvidenceRemovedHandler(SellerDbContext context, IPrivateFileStore files, TimeProvider time)
    : IEventHandler<EvidenceRemoved>
{
    public async Task HandleAsync(EvidenceRemoved integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var file = await context.EvidenceFiles.AsNoTracking().SingleOrDefaultAsync(
                row => row.Id == integrationEvent.AggregateId && row.State == EvidenceFileState.Removed, cancellationToken)
            ?? throw new EventFailedException("file_not_found", permanent: true);
        // The retries of the outbox do the waiting. With its default settings they reach well past this time.
        if (file.MayStillUpload(time.GetUtcNow()))
            throw new EventFailedException("upload_running");

        await delivery.EnsureLeaseAsync(cancellationToken);
        var deleted = await files.DeleteAsync(file.ObjectKey, cancellationToken);
        if (deleted.IsFailure)
            throw new EventFailedException(deleted.Errors[0].Code);
    }
}
