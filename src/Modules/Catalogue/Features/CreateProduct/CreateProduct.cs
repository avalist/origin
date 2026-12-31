using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.CreateProduct;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CreateProductCommand(string Category, string Title) : ICommand<Result<DraftResponse>>;

internal sealed class CreateProductValidator : AbstractValidator<CreateProductCommand>
{
    public CreateProductValidator()
    {
        RuleFor(row => row.Title).Must(ProductDraft.ValidTitle)
            .WithErrorCode("product_title_required").WithMessage("Enter a title.")
            .Must(value => ProductDraft.Fits(value?.Trim(), ProductDraft.TitleLength)).WithErrorCode("text_too_long")
            .WithMessage($"Use at most {ProductDraft.TitleLength} characters.");
        RuleFor(row => row.Category).Must(category => TaxonomySchema.AllowsField(category, "format"))
            .WithErrorCode("product_category_invalid").WithMessage("Choose a supported category.");
    }
}

internal sealed class CreateProductHandler(CatalogueDbContext context, ProductAccess access)
    : ICommandHandler<CreateProductCommand, Result<DraftResponse>>
{
    public async Task<Result<DraftResponse>> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        var scope = await access.CategoriesAsync(cancellationToken);
        if (!scope.TryGetValue(out var categories))
            return scope.Errors[0];
        if (!categories.Contains(request.Category))
            return ProductAccess.Forbidden();

        var product = new Product(access.BrandId, Guid.NewGuid(), request.Category);
        var draft = new ProductDraft
        {
            BrandId = product.BrandId, ProductId = product.Id, Title = request.Title.Trim(),
            Attributes = new(1, product.Category, new())
        };
        context.Products.Add(product);
        context.Drafts.Add(draft);
        access.Record(draft, "product.created");
        await context.SaveChangesAsync(cancellationToken);
        return DraftResponse.From(draft, [], null, isRestricted: false);
    }
}

internal static class CreateProductEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("", async (CreateProductCommand command, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken))
                    .ToHttpResult(draft => TypedResults.Created($"/api/v1/brand/products/{draft.Id}", draft)))
            .Produces<DraftResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("CreateProduct")
            .WithTags("Brand");
}
