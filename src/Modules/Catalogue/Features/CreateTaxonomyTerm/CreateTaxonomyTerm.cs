using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.Shared;
using Origin.Modules.Catalogue.Infrastructure;

namespace Origin.Modules.Catalogue.Features.CreateTaxonomyTerm;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record CreateTaxonomyTermCommand(string Category, string Field, string Code, string Label)
    : ICommand<Result<TaxonomyTermResponse>>;

internal sealed class CreateTaxonomyTermValidator : AbstractValidator<CreateTaxonomyTermCommand>
{
    public CreateTaxonomyTermValidator()
    {
        RuleFor(command => command.Field).Must((command, field) => TaxonomySchema.AllowsField(command.Category, field))
            .WithErrorCode("taxonomy_field_invalid").WithMessage("Choose a field in a supported category.");
        RuleFor(command => command.Code).Must(TaxonomySchema.IsCode)
            .WithErrorCode("taxonomy_code_invalid").WithMessage("Use a stable lowercase code with letters, digits and underscores.");
        RuleFor(command => command.Label).Must(TaxonomySchema.IsLabel)
            .WithErrorCode("taxonomy_label_invalid").WithMessage("Enter a label of up to 100 characters without control characters.");
    }
}

internal sealed class CreateTaxonomyTermHandler(CatalogueDbContext context, IActorContext actor, TimeProvider time)
    : ICommandHandler<CreateTaxonomyTermCommand, Result<TaxonomyTermResponse>>
{
    public async Task<Result<TaxonomyTermResponse>> Handle(CreateTaxonomyTermCommand request, CancellationToken cancellationToken)
    {
        if (await context.Terms.AnyAsync(row => row.Category == request.Category && row.Field == request.Field &&
                row.Code == request.Code, cancellationToken))
            return DuplicateCode();

        if (!TaxonomySchema.AllowsAddition(request.Category, request.Field))
            return Error.Validation("taxonomy_field_fixed", "This field has a fixed set of choices.", "field");

        var term = new TaxonomyTerm(Guid.NewGuid(), request.Category, request.Field, request.Code, request.Label.Trim());
        context.Add(term);
        context.RecordRevision(term, actor, time, "taxonomy_term.created");
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: CatalogueDbContext.UniqueTermCode })
        {
            return DuplicateCode();
        }

        return Result<TaxonomyTermResponse>.Success(TaxonomyTermResponse.From(term));
    }

    private static Error DuplicateCode() => Error.Conflict("taxonomy_code_used", "This code is already reserved in the field.");
}

internal sealed class CreateTaxonomyTermEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("", async (CreateTaxonomyTermCommand command, ISender sender, CancellationToken cancellationToken) =>
                (await sender.Send(command, cancellationToken))
                    .ToHttpResult(term => TypedResults.Created((string?)null, term)))
            .Produces<TaxonomyTermResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status409Conflict)
            .WithName("CreateTaxonomyTerm")
            .WithTags("Admin");
}
