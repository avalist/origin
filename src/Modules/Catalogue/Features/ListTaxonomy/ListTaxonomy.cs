using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.ListTaxonomy;

internal sealed record ListTaxonomyQuery(string Category, string Field) : IQuery<Result<TaxonomyTermResponse[]>>;

internal sealed class ListTaxonomyValidator : AbstractValidator<ListTaxonomyQuery>
{
    public ListTaxonomyValidator() =>
        RuleFor(query => query.Field).Must((query, field) => TaxonomySchema.AllowsField(query.Category, field))
            .WithErrorCode("taxonomy_field_invalid").WithMessage("Choose a field in a supported category.");
}

internal sealed class ListTaxonomyHandler(CatalogueDbContext context)
    : IQueryHandler<ListTaxonomyQuery, Result<TaxonomyTermResponse[]>>
{
    public async Task<Result<TaxonomyTermResponse[]>> Handle(ListTaxonomyQuery request, CancellationToken cancellationToken)
    {
        var terms = await context.Terms.AsNoTracking()
            .Where(row => row.Category == request.Category && row.Field == request.Field)
            .OrderBy(row => row.Code).ToListAsync(cancellationToken);
        return Result<TaxonomyTermResponse[]>.Success([.. terms.Select(TaxonomyTermResponse.From)]);
    }
}

internal sealed class ListTaxonomyEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("", async (string category, string field, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(new ListTaxonomyQuery(category, field), cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<TaxonomyTermResponse[]>()
            .ProducesProblems(StatusCodes.Status400BadRequest)
            .WithName("ListTaxonomy")
            .WithTags("Admin");
}
