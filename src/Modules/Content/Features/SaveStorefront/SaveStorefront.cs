using System.Globalization;
using System.Text.Json.Serialization;
using FluentValidation;
using FluentValidation.Results;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;

namespace Origin.Modules.Content.Features.SaveStorefront;

/// <param name="Version">The version that the content is based on.</param>
/// <param name="SaveId">Made by the client for each new content. Sending the same save again returns its result.</param>
/// <param name="Content">Replaces the whole draft.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record SaveStorefrontRequest(
    [property: JsonRequired] int Version,
    [property: JsonRequired] Guid SaveId,
    [property: JsonRequired] StorefrontContent Content);

/// <param name="KeepsNewerFormat">Refuses to replace a draft with something that an earlier route cannot describe.</param>
internal sealed record SaveStorefrontCommand(int Version, Guid SaveId, StorefrontContent Content, bool KeepsNewerFormat = false)
    : ICommand<Result<StorefrontResponse>>;

internal sealed class SaveStorefrontValidator : AbstractValidator<SaveStorefrontCommand>
{
    public SaveStorefrontValidator() =>
        RuleFor(row => row.Content).Custom((content, context) =>
        {
            foreach (var error in content?.Check() ?? [ContentError.BlockInvalid("content")])
                context.AddFailure(new ValidationFailure(error.Field, error.Message) { ErrorCode = error.Code });
        });
}

internal sealed class SaveStorefrontHandler(
    ContentDbContext context, StorefrontAccess access, StorefrontReader reader, IPublishedProducts products,
    IActorContext actor, TimeProvider time)
    : ICommandHandler<SaveStorefrontCommand, Result<StorefrontResponse>>
{
    public async Task<Result<StorefrontResponse>> Handle(SaveStorefrontCommand request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (!allowed.TryGetValue(out var brand))
            return allowed.Errors[0];

        var (brandId, content) = (access.BrandId, request.Content);
        // Asked before the lock, so that a save does not wait for a second database connection while it holds one.
        var qualified = await QualifiedReferences.LoadAsync(products, brandId, brand, content, cancellationToken);
        var doubtful = content.References().Where(reference => !qualified.Contains(reference)).ToList();
        var isRestricted = await access.IsRestrictedAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var storefront = await context.LockStorefrontAsync(brandId, time.GetUtcNow(), cancellationToken);
        var repeated = await context.Versions.AsNoTracking()
            .SingleOrDefaultAsync(row => row.BrandId == brandId && row.SaveId == request.SaveId, cancellationToken);
        if (repeated is not null)
        {
            return repeated.ContentHash == content.Fingerprint()
                ? await StorefrontResponse.CreateAsync(context, brandId, brand, repeated.Number, content, isRestricted,
                    cancellationToken)
                : ContentError.SaveIdReused();
        }

        if (storefront.Version != request.Version)
            return ContentError.Changed();
        var images = content.ImageUses().Select(use => use.Id).Distinct().ToArray();
        var problems = await CheckImagesAsync(content, images, cancellationToken);

        if (doubtful.Count > 0 || request.KeepsNewerFormat)
        {
            var read = await reader.ReadDraftAsync(brandId, cancellationToken);
            if (!read.TryGetValue(out var draft))
                return read.Errors[0];
            if (request.KeepsNewerFormat && draft.Content.NeedsCurrentFormat)
                return ContentError.FormatNewer();
            // What the draft already holds may stay in it after it stops qualifying.
            var held = draft.Content.References().Select(reference => (reference.Kind, reference.Id)).ToHashSet();
            problems.AddRange(doubtful.Where(reference => !held.Contains((reference.Kind, reference.Id)))
                .Select(ContentError.NotAvailable));
        }

        if (problems.Count > 0)
            return Result<StorefrontResponse>.Failure(problems);

        var account = actor.AccountId!.Value;
        var version = storefront.Record(content, request.SaveId, account, time.GetUtcNow());
        context.Add(version);
        context.AddRange(images.Select(id => new VersionImage(brandId, version.Id, id)));
        context.AppendAudit(new AuditEntry("storefront.saved", new AuditActor("brand_user", account.ToString()),
            new AuditTarget("storefront", brandId.ToString()), AuditOutcome.Success)
        {
            Scope = new AuditTarget("brand", brandId.ToString()),
            Changes = new AuditChanges("version").Add("version", request.Version.ToString(CultureInfo.InvariantCulture),
                version.Number.ToString(CultureInfo.InvariantCulture))
        }, time);
        await context.SaveChangesAsync(cancellationToken);
        var response = await StorefrontResponse.CreateAsync(context, brandId, brand, version.Number, content, isRestricted,
            cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    /// <summary>An unknown image and one of another brand get the same answer.</summary>
    private async Task<List<Error>> CheckImagesAsync(
        StorefrontContent content, Guid[] images, CancellationToken cancellationToken)
    {
        var known = images.Length == 0 ? [] : await context.Images
            .Where(row => row.BrandId == access.BrandId && images.Contains(row.Id) && row.State == ImageState.Active)
            .Select(row => row.Id).ToListAsync(cancellationToken);
        return [.. content.ImageUses().Where(use => !known.Contains(use.Id))
            .Select(use => Error.Validation("image_unknown", "Choose an image from the library.", use.Field))];
    }
}

internal static class SaveStorefrontEndpoint
{
    public const int MaxBodyBytes = 256 * 1024;

    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/draft", async (SaveStorefrontRequest request, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new SaveStorefrontCommand(request.Version, request.SaveId, request.Content),
                    cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))
            .Produces<StorefrontResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge, StatusCodes.Status503ServiceUnavailable)
            .WithName("SaveStorefrontDraft")
            .WithTags("Brand");
}
