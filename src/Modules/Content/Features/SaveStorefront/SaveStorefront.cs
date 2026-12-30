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
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Content.Domain;
using Origin.Modules.Content.Features.Shared;
using Origin.Modules.Content.Infrastructure;
using Origin.Modules.Content.Infrastructure.Cms;

namespace Origin.Modules.Content.Features.SaveStorefront;

/// <param name="Version">The version that the content is based on.</param>
/// <param name="SaveId">Made by the client for each new content. Sending the same save again returns its result.</param>
/// <param name="Content">Replaces the whole draft.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record SaveStorefrontCommand(
    [property: JsonRequired] int Version,
    [property: JsonRequired] Guid SaveId,
    [property: JsonRequired] StorefrontContent Content) : ICommand<Result<StorefrontResponse>>;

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
    ContentDbContext context, StorefrontAccess access, CmsClient cms, IActorContext actor, TimeProvider time)
    : ICommandHandler<SaveStorefrontCommand, Result<StorefrontResponse>>
{
    public async Task<Result<StorefrontResponse>> Handle(SaveStorefrontCommand request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckAsync(cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        var (brandId, content, hash) = (access.BrandId, request.Content, request.Content.Fingerprint());
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var storefront = await context.LockStorefrontAsync(brandId, time.GetUtcNow(), cancellationToken);
        var repeated = await context.Versions.AsNoTracking()
            .SingleOrDefaultAsync(row => row.BrandId == brandId && row.SaveId == request.SaveId, cancellationToken);
        if (repeated is not null)
        {
            return repeated.ContentHash == hash
                ? await StorefrontResponse.CreateAsync(context, brandId, repeated.Number, content, cancellationToken)
                : ContentError.SaveIdReused();
        }

        if (storefront.Version != request.Version)
            return ContentError.Changed();
        var images = content.ImageUses().Select(use => use.Id).Distinct().ToArray();
        var problems = await CheckReferencesAsync(content, images, cancellationToken);
        if (problems.Count > 0)
            return Result<StorefrontResponse>.Failure(problems);

        // The lock stays while the CMS works, so that no other save of this brand can come between.
        var stored = await cms.StoreAsync(brandId, storefront.DocumentId, request.SaveId, content, hash, cancellationToken);
        if (!stored.TryGetValue(out var place))
            return stored.Errors[0];

        var account = actor.AccountId!.Value;
        var version = storefront.Record(place.DocumentId, place.VersionId, request.SaveId, hash, content.SchemaVersion,
            account, time.GetUtcNow());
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
        var response = await StorefrontResponse.CreateAsync(context, brandId, version.Number, content, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return response;
    }

    /// <summary>An unknown reference and one of another brand get the same answer.</summary>
    private async Task<List<Error>> CheckReferencesAsync(
        StorefrontContent content, Guid[] images, CancellationToken cancellationToken)
    {
        var known = images.Length == 0 ? [] : await context.Images
            .Where(row => row.BrandId == access.BrandId && images.Contains(row.Id) && row.State == ImageState.Active)
            .Select(row => row.Id).ToListAsync(cancellationToken);
        var problems = content.ImageUses().Where(use => !known.Contains(use.Id))
            .Select(use => Error.Validation("image_unknown", "Choose an image from the library.", use.Field)).ToList();

        // R1-FS08 C04 connects products and verified channels. Until then none can be confirmed, so none is accepted.
        foreach (var (index, block) in content.Blocks.Index())
        {
            if (block.Type == StorefrontBlock.Products)
                problems.Add(Error.Validation("product_not_available", "Choose an approved product.", $"blocks[{index}].productIds"));
            if (block.Type == StorefrontBlock.Contact)
                problems.Add(Error.Validation("channel_not_available", "Choose a verified channel.", $"blocks[{index}].channelIds"));
        }

        return problems;
    }
}

internal static class SaveStorefrontEndpoint
{
    private const int MaxBodyBytes = 256 * 1024;

    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("", async (SaveStorefrontCommand command, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(MaxBodyBytes))
            .Produces<StorefrontResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict,
                StatusCodes.Status413PayloadTooLarge, StatusCodes.Status503ServiceUnavailable)
            .WithName("SaveStorefront")
            .WithTags("Brand");
}
