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
    [property: JsonRequired] string? Description, [property: JsonRequired] string? Claims, AttributesV1 Attributes);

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
        var ids = selected.Select(pair => pair.Id!.Value).ToArray();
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

        draft.Title = input.Title.Trim();
        draft.Description = input.Description;
        draft.Claims = input.Claims;
        draft.Attributes = previous with { Values = input.Attributes };
        access.Record(draft, "product.edited");
        try
        {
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
