using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.ChangeBrand;

/// <summary><c>Version</c> is the one the operator saw.</summary>
internal sealed record ChangeBrandCommand(string Name, IReadOnlyList<string> Categories, int Version)
    : ICommand<Result>, IBrandDetails
{
    [JsonIgnore]
    public Guid Id { get; init; }
}

internal sealed class ChangeBrandValidator : AbstractValidator<ChangeBrandCommand>
{
    public ChangeBrandValidator() => this.CheckDetails();
}

internal sealed class ChangeBrandCommandHandler(SellerDbContext context, IActorContext actor, TimeProvider time)
    : ICommandHandler<ChangeBrandCommand, Result>
{
    public async Task<Result> Handle(ChangeBrandCommand request, CancellationToken cancellationToken)
    {
        var brand = await context.Brands.SingleOrDefaultAsync(row => row.Id == request.Id, cancellationToken);
        if (brand is null)
            return BrandError.Unknown();
        if (brand.Version != request.Version)
            return BrandError.Changed();

        var (name, categories) = (brand.Name, string.Join(',', brand.Categories));
        brand.Change(request.Name, request.Categories);
        var target = new AuditTarget("brand", brand.Id.ToString());
        context.AppendAudit(
            new AuditEntry(AuditActions.BrandChanged, new AuditActor("operator", actor.AccountId!.Value.ToString()),
                target, AuditOutcome.Success)
            {
                Scope = target,
                Changes = new AuditChanges("name", "categories")
                    .Add("name", name, brand.Name)
                    .Add("categories", categories, string.Join(',', brand.Categories))
            },
            time);
        try
        {
            await context.SaveChangesAsync(cancellationToken);
            return Result.Success();
        }
        catch (DbUpdateConcurrencyException)
        {
            return BrandError.Changed();
        }
    }
}

internal sealed class ChangeBrandEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{BrandResponses.Path}/{{id:guid}}",
                async (Guid id, ChangeBrandCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { Id = id }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.BrandManage)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("ChangeBrand")
            .WithTags("Admin");
}
