using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Auditing;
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

internal static class StorefrontImages
{
    /// <summary>The library of a brand.</summary>
    public static IQueryable<StorefrontImage> LibraryOf(this ContentDbContext context, Guid brandId) =>
        context.Images.Where(row => row.BrandId == brandId && row.State == ImageState.Active);

    /// <summary>The images that the current draft of a brand uses.</summary>
    public static IQueryable<Guid> DraftImagesOf(this ContentDbContext context, Guid brandId) =>
        from storefront in context.Storefronts
        join use in context.VersionImages
            on new { storefront.BrandId, VersionId = storefront.CurrentVersionId }
            equals new { use.BrandId, VersionId = (Guid?)use.VersionId }
        where storefront.BrandId == brandId
        select use.ImageId;

    public static void AuditImage(
        this ContentDbContext context, string action, StorefrontImage image, IActorContext actor, TimeProvider time) =>
        context.AppendAudit(new AuditEntry(action, new AuditActor("brand_user", actor.AccountId!.Value.ToString()),
            new AuditTarget("storefront_image", image.Id.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", image.BrandId.ToString())
        }, time);
}

internal sealed record ListStorefrontImages : IQuery<Result<StorefrontLibraryResponse>>;

/// <param name="Images">Oldest first.</param>
/// <param name="Limit">How many images the library can have.</param>
internal sealed record StorefrontLibraryResponse(IReadOnlyList<StorefrontImageResponse> Images, int Limit);

/// <param name="InUse">The current draft uses it, so it cannot be removed.</param>
internal sealed record StorefrontImageResponse(Guid Id, bool InUse);

internal sealed class ListStorefrontImagesHandler(ContentDbContext context, StorefrontAccess access)
    : IQueryHandler<ListStorefrontImages, Result<StorefrontLibraryResponse>>
{
    public async Task<Result<StorefrontLibraryResponse>> Handle(ListStorefrontImages request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var used = context.DraftImagesOf(access.BrandId);
        var images = await context.LibraryOf(access.BrandId).OrderBy(row => row.RightsConfirmedAt).ThenBy(row => row.Id)
            .Select(row => new StorefrontImageResponse(row.Id, used.Contains(row.Id))).ToListAsync(cancellationToken);
        return new StorefrontLibraryResponse(images, StorefrontImage.Limit);
    }
}

internal sealed record OpenStorefrontImage(Guid ImageId) : IQuery<Result<StorefrontImageContent>>;

internal sealed record StorefrontImageContent(Stream Content, string ContentType);

internal sealed class OpenStorefrontImageHandler(ContentDbContext context, StorefrontAccess access,
    [FromKeyedServices(PrivateFileExtensions.StorefrontImages)] IPrivateFileStore files)
    : IQueryHandler<OpenStorefrontImage, Result<StorefrontImageContent>>
{
    public async Task<Result<StorefrontImageContent>> Handle(OpenStorefrontImage request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];
        var image = await context.LibraryOf(access.BrandId).AsNoTracking()
            .SingleOrDefaultAsync(row => row.Id == request.ImageId, cancellationToken);
        if (image is null)
            return ContentError.ImageUnknown();
        var opened = await files.OpenAsync(image.ObjectKey, cancellationToken);
        return opened.Map(content => new StorefrontImageContent(content, image.ContentType));
    }
}

internal sealed record RemoveStorefrontImage(Guid ImageId) : ICommand<Result>;

internal sealed class RemoveStorefrontImageHandler(ContentDbContext context, StorefrontAccess access, IActorContext actor,
    RecoverySettings recovery, TimeProvider time) : ICommandHandler<RemoveStorefrontImage, Result>
{
    public async Task<Result> Handle(RemoveStorefrontImage request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        // The same lock as a save, so no save can start to use the image meanwhile.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockStorefrontAsync(access.BrandId, time.GetUtcNow(), cancellationToken);
        var image = await context.LibraryOf(access.BrandId)
            .SingleOrDefaultAsync(row => row.Id == request.ImageId, cancellationToken);
        if (image is null)
            return ContentError.ImageUnknown();
        if (await context.DraftImagesOf(access.BrandId).ContainsAsync(image.Id, cancellationToken))
            return ContentError.ImageInUse();

        // The file of an image that a requested version uses must stay, so its removal publishes nothing.
        var isRequested = await (
            from publication in context.Publications
            join use in context.VersionImages
                on new { publication.BrandId, publication.VersionId } equals new { use.BrandId, use.VersionId }
            where use.BrandId == access.BrandId && use.ImageId == image.Id
            select use).AnyAsync(cancellationToken);
        image.State = isRequested ? ImageState.Detached : ImageState.Removed;
        if (!isRequested)
            context.AppendEvent(new ImageRemoved(image.Id), recovery, time);
        context.AuditImage("storefront.image_removed", image, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}
