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
    [property: JsonRequired] VariantInput[] Variants);

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EditProductCommand(Guid Id, ProductReplacement Draft) : ICommand<Result<DraftResponse>>;

internal sealed class EditProductValidator : AbstractValidator<EditProductCommand>
{
    public EditProductValidator()
    {
        RuleFor(row => row.Draft.Title).Must(ProductDraft.ValidTitle).OverridePropertyName("Title")
            .WithErrorCode("product_title_required").WithMessage("Enter a title.");
        RuleFor(row => row.Draft.Version).GreaterThan(0).OverridePropertyName("Version")
            .WithErrorCode("product_version_invalid").WithMessage("Send the current version.");
        RuleFor(row => row.Draft.Description).Must(ProductDraft.IsText).OverridePropertyName("Description")
            .WithErrorCode("description_invalid").WithMessage("Enter plain text.");
        RuleFor(row => row.Draft.Claims).Must(ProductDraft.IsText).OverridePropertyName("Claims")
            .WithErrorCode("claims_invalid").WithMessage("Enter plain text.");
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
}

internal sealed class EditProductHandler(CatalogueDbContext context, ProductAccess access)
    : ICommandHandler<EditProductCommand, Result<DraftResponse>>
{
    public async Task<Result<DraftResponse>> Handle(EditProductCommand request, CancellationToken cancellationToken)
    {
        var found = await access.FindAsync(request.Id, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        var input = request.Draft;
        if (draft.Version != input.Version)
            return Changed();

        var previous = draft.Attributes;
        if (!input.Attributes.Fits(previous.Category))
            return Error.Validation("attributes_invalid", "Check category fields and cacao percentage.", "attributes");

        var selected = input.Attributes.Terms(previous.Category).Where(pair => pair.Id.HasValue).ToArray();
        var ids = selected.Select(pair => pair.Id!.Value)
            .Concat(input.Variants.Select(row => row.Format))
            .Concat(input.Variants.Where(row => row.Grind.HasValue).Select(row => row.Grind!.Value))
            .Distinct().ToArray();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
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

        var existing = draft.Variants.ToDictionary(row => row.Id);
        var combinations = new HashSet<(int, Guid, Guid?)>();
        var replacements = new List<ProductVariant>();
        foreach (var row in input.Variants)
        {
            ProductVariant? original = null;
            if (row.Id.HasValue && !existing.Remove(row.Id.Value, out original))
                return Error.Validation("variant_unknown", "Choose an existing variant once.", $"variants[{replacements.Count}].id");
            if (!row.Fits(previous.Category, terms, original))
                return Error.Validation("variant_terms_invalid", "Check the format and grind.", $"variants[{replacements.Count}].format");
            if (!combinations.Add((row.Grams, row.Format, row.Grind)))
                return Error.Conflict("variant_duplicate", "Each weight, format and grind must be unique.");
            replacements.Add(new ProductVariant(draft.BrandId, draft.ProductId, row.Id ?? Guid.CreateVersion7(),
                row.Grams, row.Format, row.Grind, row.ToSatang()!.Value, row.Availability));
        }

        draft.Title = input.Title.Trim();
        draft.Description = input.Description;
        draft.Claims = input.Claims;
        draft.Attributes = previous with { Values = input.Attributes };
        access.Record(draft, "product.edited");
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

        return DraftResponse.From(draft, terms.Values);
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
