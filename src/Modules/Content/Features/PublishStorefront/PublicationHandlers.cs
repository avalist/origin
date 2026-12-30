using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content.Features.PublishStorefront;

/// <param name="AggregateId">The publication.</param>
/// <param name="AggregateVersion">Its generation.</param>
/// <param name="BrandId">The brand that owns it.</param>
internal sealed record StorefrontPublishRequested(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "content.storefront_publish_requested.v1";
}

/// <summary>Delivered when the deadline of the request has passed.</summary>
/// <param name="AggregateId">The publication.</param>
/// <param name="AggregateVersion">Its generation.</param>
/// <param name="BrandId">The brand that owns it.</param>
internal sealed record StorefrontPublishOverdue(Guid AggregateId, int AggregateVersion, Guid BrandId) : IIntegrationEvent
{
    public static string EventType => "content.storefront_publish_overdue.v1";
}

/// <summary>
/// Reads the requested version and lets <see cref="Storefront.Decide"/> decide. The result is saved here, under the
/// lock, and not with the receipt. That is safe because a request that has ended never changes again.
/// </summary>
internal sealed partial class StorefrontPublishRequestedHandler(ContentDbContext context, IActivityGate gate,
    IVerifiedBrands brands, CmsClient cms, TimeProvider time, ILogger<StorefrontPublishRequestedHandler> logger)
    : IEventHandler<StorefrontPublishRequested>
{
    public async Task HandleAsync(
        StorefrontPublishRequested integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var (id, brandId) = (integrationEvent.AggregateId, integrationEvent.BrandId);
        var found = await (
            from request in context.Publications
            join row in context.Versions on new { request.BrandId, Id = request.VersionId } equals new { row.BrandId, row.Id }
            where request.BrandId == brandId && request.Id == id
            select new { request.Status, Version = row }).AsNoTracking().SingleOrDefaultAsync(cancellationToken)
            ?? throw new EventFailedException("publication_not_found", permanent: true);
        if (found.Status != PublicationStatus.Pending)
            return;

        StoredContent? stored = null;
        var refusal = await RefusalAsync(brandId, cancellationToken);
        if (refusal is null)
        {
            await delivery.EnsureLeaseAsync(cancellationToken);
            var read = await cms.InspectAsync(brandId, found.Version.CmsVersionId, cancellationToken);
            if (!read.TryGetValue(out stored) && read.Errors[0].Code != PublicationFailure.ContentInvalid)
                throw new EventFailedException("cms_unavailable");
        }

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var storefront = await context.LockStorefrontAsync(brandId, time.GetUtcNow(), cancellationToken);
        var publication = await context.Publications.SingleAsync(
            row => row.BrandId == brandId && row.Id == id, cancellationToken);
        // Asked again, because it can have changed while the CMS answered.
        refusal ??= await RefusalAsync(brandId, cancellationToken);
        if (!storefront.Decide(publication, found.Version, refusal, stored, time.GetUtcNow()))
            return;

        if (publication.FailureCode is { } code)
            LogFailed(logger, brandId, code);
        context.AuditDecision(publication, found.Version.Number, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Null if the brand may publish now.</summary>
    private async Task<string?> RefusalAsync(Guid brandId, CancellationToken cancellationToken)
    {
        if ((await gate.CheckAsync(Activity.PublicPublishing, brandId, cancellationToken)).IsFailure)
            return PublicationFailure.ActivityUnavailable;
        return await brands.FindAsync(brandId, cancellationToken) is null ? PublicationFailure.ScopeDenied : null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "The request to publish storefront {BrandId} failed: {FailureCode}")]
    private static partial void LogFailed(ILogger logger, Guid brandId, string failureCode);
}

/// <summary>Ends a request that nothing has acknowledged in time. Saved like a decision.</summary>
internal sealed class StorefrontPublishOverdueHandler(ContentDbContext context, TimeProvider time)
    : IEventHandler<StorefrontPublishOverdue>
{
    public async Task HandleAsync(
        StorefrontPublishOverdue integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockStorefrontAsync(integrationEvent.BrandId, time.GetUtcNow(), cancellationToken);
        var publication = await context.Publications.SingleOrDefaultAsync(
            row => row.BrandId == integrationEvent.BrandId && row.Id == integrationEvent.AggregateId, cancellationToken)
            ?? throw new EventFailedException("publication_not_found", permanent: true);
        if (!publication.Fail(PublicationFailure.NotAcknowledged, time.GetUtcNow()))
            return;

        var version = await context.Versions.Where(row => row.BrandId == publication.BrandId && row.Id == publication.VersionId)
            .Select(row => row.Number).SingleAsync(cancellationToken);
        context.AuditDecision(publication, version, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}

internal static class PublicationAudit
{
    /// <summary>Records what the worker decided.</summary>
    public static void AuditDecision(this ContentDbContext context, Publication publication, int version, TimeProvider time) =>
        context.AuditPublication(
            publication.Status == PublicationStatus.Acknowledged ? "storefront.acknowledged" : "storefront.publish_failed",
            new AuditActor("system", "background_jobs"), publication, version, time);

    public static void AuditPublication(this ContentDbContext context, string action, AuditActor actor,
        Publication publication, int version, TimeProvider time)
    {
        var changes = new AuditChanges("version", "failureCode")
            .Add("version", null, version.ToString(CultureInfo.InvariantCulture));
        if (publication.FailureCode is { } code)
            changes.Add("failureCode", null, code);
        context.AppendAudit(new AuditEntry(action, actor, new AuditTarget("storefront_publication", publication.Id.ToString()),
            publication.Status == PublicationStatus.Failed ? AuditOutcome.Failed : AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", publication.BrandId.ToString()),
            Changes = changes
        }, time);
    }
}
