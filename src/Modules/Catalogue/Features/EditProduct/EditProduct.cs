using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.EditProduct;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record ProductReplacement(int Version, string Title,
    [property: JsonRequired] string? Description, [property: JsonRequired] string? Claims, AttributesV1 Attributes,
    [property: JsonRequired] VariantInput[] Variants,
    [property: JsonRequired] Guid[] Tastes, [property: JsonRequired] Guid? PrimaryTaste,
    [property: JsonRequired] Guid[] Tags, [property: JsonRequired] string? Notes,
    [property: JsonRequired] Guid[] ImageIds, [property: JsonRequired] Guid? CoverImageId);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EditProductCommand(Guid Id, ProductReplacement Draft) : ICommand<Result<DraftResponse>>;

internal sealed class EditProductValidator : AbstractValidator<EditProductCommand>
{
    public EditProductValidator()
    {
        RuleFor(row => row.Draft.Title).Must(ProductDraft.ValidTitle).OverridePropertyName("Title")
            .WithErrorCode("product_title_required").WithMessage("Enter a title.")
            .Must(value => ProductDraft.Fits(value?.Trim(), ProductDraft.TitleLength)).WithErrorCode("text_too_long")
            .WithMessage($"Use at most {ProductDraft.TitleLength} characters.");
        RuleFor(row => row.Draft.Version).GreaterThan(0).OverridePropertyName("Version")
            .WithErrorCode("product_version_invalid").WithMessage("Send the current version.");
        RuleFor(row => row.Draft.Description).Must(ProductDraft.IsText).OverridePropertyName("Description")
            .WithErrorCode("description_invalid").WithMessage("Enter plain text.")
            .Must(value => ProductDraft.Fits(value, ProductDraft.DescriptionLength)).WithErrorCode("text_too_long")
            .WithMessage($"Use at most {ProductDraft.DescriptionLength} characters.");
        RuleFor(row => row.Draft.Claims).Must(ProductDraft.IsText).OverridePropertyName("Claims")
            .WithErrorCode("claims_invalid").WithMessage("Enter plain text.")
            .Must(value => ProductDraft.Fits(value, ProductDraft.ClaimsLength)).WithErrorCode("text_too_long")
            .WithMessage($"Use at most {ProductDraft.ClaimsLength} characters.");
        RuleFor(row => row.Draft.Notes).Must(ProductDraft.IsText).OverridePropertyName("Notes")
            .WithErrorCode("notes_invalid").WithMessage("Enter plain text.")
            .Must(value => ProductDraft.Fits(value, ProductDraft.NotesLength)).WithErrorCode("text_too_long")
            .WithMessage($"Use at most {ProductDraft.NotesLength} characters.");
        RuleFor(row => row.Draft.ImageIds).Must(Unique).OverridePropertyName("ImageIds")
            .WithErrorCode("images_invalid").WithMessage("Send each attached image once.");
        RuleFor(row => row.Draft.Tastes).Must(Unique).OverridePropertyName("Tastes")
            .WithErrorCode("tastes_invalid").WithMessage("Send each taste once.");
        RuleFor(row => row.Draft.Tags).Must(Unique).OverridePropertyName("Tags")
            .WithErrorCode("tags_invalid").WithMessage("Send each tag once.");
        RuleFor(row => row.Draft.PrimaryTaste).Must((row, primary) =>
                row.Draft.Tastes is { } tastes && (primary.HasValue ? tastes.Contains(primary.Value) : tastes.Length == 0))
            .OverridePropertyName("PrimaryTaste").WithErrorCode("primary_taste_invalid")
            .WithMessage("Choose one primary from the selected tastes.");
        RuleFor(row => row.Draft.Attributes).NotNull().OverridePropertyName("Attributes")
            .WithErrorCode("attributes_required").WithMessage("Send the attributes.");
        RuleFor(row => row.Draft.Variants).NotNull().OverridePropertyName("Variants")
            .WithErrorCode("variants_required").WithMessage("Send the variants.");
        RuleForEach(row => row.Draft.Variants)
            .NotNull().OverridePropertyName("Variants").WithErrorCode("variant_required").WithMessage("Send a complete variant.")
            .ChildRules(variant =>
            {
                variant.RuleFor(row => row.Grams).GreaterThan(0)
                    .WithErrorCode("grams_invalid").WithMessage("Enter positive whole grams.");
                variant.RuleFor(row => row.PriceThb).Must((row, _) => row.ToSatang().HasValue)
                    .WithErrorCode("price_invalid").WithMessage("Enter a positive THB amount with at most two decimal places.");
                variant.RuleFor(row => row.Availability).Must(ProductVariant.IsAvailability)
                    .WithErrorCode("availability_invalid").WithMessage("Choose a valid availability.");
            });
    }

    private static bool Unique(Guid[]? ids) => ids is not null && ids.Distinct().Count() == ids.Length;
}

internal sealed class EditProductHandler(CatalogueDbContext context, ProductAccess access)
    : ICommandHandler<EditProductCommand, Result<DraftResponse>>
{
    public async Task<Result<DraftResponse>> Handle(EditProductCommand request, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await access.FindEditableAsync(request.Id, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        var input = request.Draft;
        if (draft.Version != input.Version)
            return Changed();

        await access.LoadSectionsAsync(draft, cancellationToken);
        var positions = input.ImageIds.Select((id, index) => (id, index)).ToDictionary(pair => pair.id, pair => pair.index);
        if (positions.Count != draft.Images.Count || draft.Images.Any(image => !positions.ContainsKey(image.Id)))
            return Error.Validation("images_invalid", "Send the attached images in order.", "imageIds");
        if (input.CoverImageId is { } cover ? !positions.ContainsKey(cover) : positions.Count != 0)
            return Error.Validation("cover_invalid", "Choose an attached cover image.", "coverImageId");
        foreach (var image in draft.Images)
            image.Position = positions[image.Id];
        draft.CoverImageId = input.CoverImageId;
        var previous = draft.Attributes;
        if (!input.Attributes.Fits(previous.Category))
            return Error.Validation("attributes_invalid", "Check category fields and cacao percentage.", "attributes");

        var selected = input.Attributes.Terms(previous.Category).Where(pair => pair.Id.HasValue).ToArray();
        var ids = selected.Select(pair => pair.Id!.Value)
            .Concat(input.Tastes).Concat(input.Tags)
            .Concat(input.Variants.Select(row => row.Format))
            .Concat(input.Variants.Where(row => row.Grind.HasValue).Select(row => row.Grind!.Value))
            .Distinct().ToArray();
        var terms = await context.Terms.FromSql(
            $"SELECT * FROM catalogue.terms WHERE id = ANY({ids}) ORDER BY id FOR SHARE")
            .ToDictionaryAsync(term => term.Id, cancellationToken);
        foreach (var (field, id) in selected)
        {
            if (!terms.TryGetValue(id!.Value, out var term) || term.Category != previous.Category ||
                term.Field != field || (term.Retired && !previous.Values.Terms(previous.Category).Contains((field, id))))
            {
                var key = field switch { "intended_use" => "intendedUse", "cacao_origin" => "cacaoOrigin", _ => field };
                return Error.Validation("product_term_invalid", "Choose an active term for this field.", $"attributes.{key}");
            }
        }

        bool Allowed(Guid id, string field, bool retained) =>
            terms.TryGetValue(id, out var term) && term.Category == previous.Category && term.Field == field
            && (!term.Retired || retained);

        var tastes = input.Tastes.Select(id => new DraftTaste(draft.BrandId, draft.ProductId, id)).ToHashSet();
        var tags = input.Tags.Select(id => new DraftTag(draft.BrandId, draft.ProductId, id)).ToHashSet();
        if (tastes.Any(row => !Allowed(row.TermId, "taste", draft.Tastes.Contains(row)
                && (row.TermId != input.PrimaryTaste || row.TermId == draft.PrimaryTaste))))
            return Error.Validation("taste_invalid", "Choose an active taste for this category.", "tastes");
        if (tags.Any(row => !Allowed(row.TermId, "tag", draft.Tags.Contains(row))))
            return Error.Validation("tag_invalid", "Choose an active tag for this category.", "tags");

        var existing = draft.Variants.ToDictionary(row => row.Id);
        var combinations = new HashSet<(int, Guid, Guid?)>();
        var replacements = new List<ProductVariant>();
        var now = DateTimeOffset.UtcNow;
        foreach (var row in input.Variants)
        {
            ProductVariant? original = null;
            if (row.Id.HasValue && !existing.Remove(row.Id.Value, out original))
                return Error.Validation("variant_unknown", "Choose an existing variant once.", $"variants[{replacements.Count}].id");
            if (!row.Fits(previous.Category, terms, original))
                return Error.Validation("variant_terms_invalid", "Check the format and grind.", $"variants[{replacements.Count}].format");
            if (!combinations.Add((row.Grams, row.Format, row.Grind)))
                return Error.Conflict("variant_duplicate", "Each weight, format and grind must be unique.");
            // Variants are read in the order of their IDs, so new ones get a time each to stay in the order sent.
            var id = row.Id ?? Guid.CreateVersion7(now.AddMilliseconds(replacements.Count));
            replacements.Add(new ProductVariant(draft.BrandId, draft.ProductId, id,
                row.Grams, row.Format, row.Grind, row.ToSatang()!.Value, row.Availability));
        }

        draft.Tastes.RemoveAll(row => !tastes.Contains(row));
        draft.Tastes.AddRange(tastes.Except(draft.Tastes));
        draft.Tags.RemoveAll(row => !tags.Contains(row));
        draft.Tags.AddRange(tags.Except(draft.Tags));
        draft.PrimaryTaste = input.PrimaryTaste;
        draft.Notes = input.Notes;
        draft.Title = input.Title.Trim();
        draft.Description = input.Description;
        draft.Claims = input.Claims;
        draft.Attributes = previous with { Values = input.Attributes };
        access.Record(draft, "product.edited");
        var latest = await access.FindLatestAsync(draft.ProductId, cancellationToken);
        try
        {
            // Clear changed combinations first so two stable IDs can exchange packs atomically.
            var unchanged = draft.Variants.Intersect(replacements).ToHashSet();
            draft.Variants.RemoveAll(row => !unchanged.Contains(row));
            await context.SaveChangesAsync(cancellationToken);
            draft.Variants.AddRange(replacements.Except(unchanged));
            if (replacements.Count > unchanged.Count)
                await context.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Changed();
        }

        return DraftResponse.From(
            draft, terms.Values, latest, await access.IsRestrictedAsync(draft.ProductId, cancellationToken));
    }

    private static Error Changed() => Error.Conflict("product_changed", "Reload the draft before editing again.");
}

internal static class EditProductEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/{id:guid}", async (Guid id, ProductReplacement draft, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new EditProductCommand(id, draft), cancellationToken))
                    .ToHttpResult(TypedResults.Ok))
            .Produces<DraftResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("EditProduct")
            .WithTags("Brand");
}
