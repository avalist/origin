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

namespace Origin.Modules.Catalogue.Features.UpdateTaxonomyTerm;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record UpdateTaxonomyTermCommand(int Version, string Label, [property: JsonRequired] bool Retired)
    : ICommand<Result<TaxonomyTermResponse>>
{
    [JsonIgnore]
    public Guid TermId { get; init; }
}

internal sealed class UpdateTaxonomyTermValidator : AbstractValidator<UpdateTaxonomyTermCommand>
{
    public UpdateTaxonomyTermValidator()
    {
        RuleFor(command => command.Version).GreaterThan(0)
            .WithErrorCode("taxonomy_version_invalid").WithMessage("Send the version currently shown.");
        RuleFor(command => command.Label).Must(TaxonomySchema.IsLabel)
            .WithErrorCode("taxonomy_label_invalid").WithMessage("Enter a label of up to 100 characters without control characters.");
    }
}

internal sealed class UpdateTaxonomyTermHandler(CatalogueDbContext context, IActorContext actor, TimeProvider time)
    : ICommandHandler<UpdateTaxonomyTermCommand, Result<TaxonomyTermResponse>>
{
    public async Task<Result<TaxonomyTermResponse>> Handle(UpdateTaxonomyTermCommand request, CancellationToken cancellationToken)
    {
        var term = await context.Terms.SingleOrDefaultAsync(row => row.Id == request.TermId, cancellationToken);
        if (term is null)
            return Error.NotFound("taxonomy_term_unknown", "This term was not found.");
        if (term.Version != request.Version)
            return Changed();

        var label = request.Label.Trim();
        if (term.Label == label && term.Retired == request.Retired)
            return Result<TaxonomyTermResponse>.Success(TaxonomyTermResponse.From(term));

        List<string> actions = [];
        if (term.Label != label)
            actions.Add("taxonomy_term.label_corrected");
        if (term.Retired != request.Retired)
            actions.Add(request.Retired ? "taxonomy_term.retired" : "taxonomy_term.restored");
        term.Revise(label, request.Retired);
        context.RecordRevision(term, actor, time, actions);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return Changed();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "pk_term_history" })
        {
            // The other transaction can claim the revision before EF sends the term UPDATE.
            return Changed();
        }

        return Result<TaxonomyTermResponse>.Success(TaxonomyTermResponse.From(term));
    }

    private static Error Changed() => Error.Conflict("taxonomy_term_changed", "Reload the term and try again.");
}

internal sealed class UpdateTaxonomyTermEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut("/{termId:guid}", async (Guid termId, UpdateTaxonomyTermCommand command, ISender sender,
                    CancellationToken cancellationToken) =>
                (await sender.Send(command with { TermId = termId }, cancellationToken)).ToHttpResult(TypedResults.Ok))
            .Produces<TaxonomyTermResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("UpdateTaxonomyTerm")
            .WithTags("Admin");
}
