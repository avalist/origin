using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.PublishStorefront;

/// <param name="Version">The version to publish. It must be the current one.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record PublishStorefrontCommand([property: JsonRequired] int Version)
    : ICommand<Result<StorefrontPublicationResponse>>;

/// <param name="Status">Always <c>pending</c>. The worker decides later, and an acknowledgement is not permission to show it.</param>
internal sealed record StorefrontPublicationResponse(Guid Id, string Status);

internal sealed class PublishStorefrontHandler(
    ContentDbContext context, StorefrontAccess access, StorefrontReader reader, IPublishedProducts products, IShopAddresses addresses,
    IActorContext actor, RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<PublishStorefrontCommand, Result<StorefrontPublicationResponse>>
{
    public async Task<Result<StorefrontPublicationResponse>> Handle(
        PublishStorefrontCommand request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckPublishingAsync(cancellationToken);
        if (!allowed.TryGetValue(out var brand))
            return allowed.Errors[0];

        var brandId = access.BrandId;
        if (await addresses.FindSlugAsync(brandId, cancellationToken) is null)
            return ContentError.AddressRequired();

        // Read before the lock, because a version never changes and saves should not wait for this.
        var read = await reader.ReadDraftAsync(brandId, cancellationToken);
        if (!read.TryGetValue(out var draft))
            return read.Errors[0];
        if (draft.Version != request.Version)
            return ContentError.Changed();
        var shown = draft.Content.Shown();
        if (shown.Blocks.Length == 0)
            return ContentError.Empty();
        if (!shown.Blocks.All(block => block.IsComplete()))
            return ContentError.Incomplete();
        var qualified = await QualifiedReferences.LoadAsync(products, brandId, brand, shown, cancellationToken);
        if (!shown.References().All(qualified.Contains))
            return ContentError.ReferenceInvalid();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var now = time.GetUtcNow();
        var storefront = await context.LockStorefrontAsync(brandId, now, cancellationToken);
        if (storefront.Version != request.Version)
            return ContentError.Changed();
        var images = shown.ImageUses().Select(use => use.Id).Distinct().ToArray();
        if (await context.Images.CountAsync(row => row.BrandId == brandId && images.Contains(row.Id)
                && row.State == ImageState.Active, cancellationToken) != images.Length)
            return ContentError.ReferenceInvalid();

        var waiting = await context.Publications.SingleOrDefaultAsync(
            row => row.BrandId == brandId && row.Status == PublicationStatus.Pending, cancellationToken);
        if (waiting?.Supersede(now) == true)
        {
            // Saved first, because the database allows one waiting request for each brand.
            await context.SaveChangesAsync(cancellationToken);
        }

        var account = actor.AccountId!.Value;
        var publication = storefront.Request(account, now);
        context.Add(publication);
        context.AppendEvent(new StorefrontPublishRequested(publication.Id, publication.Generation, brandId), recovery, time);
        context.AppendEvent(new StorefrontPublishOverdue(publication.Id, publication.Generation, brandId), recovery, time,
            now + Publication.Deadline);
        context.AuditPublication("storefront.publish_requested", new AuditActor("brand_user", account.ToString()),
            publication, storefront.Version, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new StorefrontPublicationResponse(publication.Id, publication.Status);
    }
}

internal static class PublishStorefrontEndpoint
{
    private const int MaxBodyBytes = 256 * 1024;

    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/publications",
                async (PublishStorefrontCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(
                        publication => TypedResults.Accepted((string?)null, publication)))
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))
            .Produces<StorefrontPublicationResponse>(StatusCodes.Status202Accepted)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge, StatusCodes.Status503ServiceUnavailable)
            .WithName("PublishStorefront")
            .WithTags("Brand");
}
