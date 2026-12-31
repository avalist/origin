using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RegisterBrand;

internal sealed record RegisterBrandCommand(string Name, IReadOnlyList<string> Categories)
    : ICommand<Result<BrandResponse>>, IBrandDetails;

internal sealed class RegisterBrandValidator : AbstractValidator<RegisterBrandCommand>
{
    public RegisterBrandValidator() => this.CheckDetails();
}

internal sealed class RegisterBrandCommandHandler(
    SellerDbContext context, IActorContext actor, BrandInactivity inactivity, TimeProvider time)
    : ICommandHandler<RegisterBrandCommand, Result<BrandResponse>>
{
    public async Task<Result<BrandResponse>> Handle(RegisterBrandCommand request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        var brand = Brand.Register(request.Name, request.Categories, now);
        context.Add(brand);
        var target = new AuditTarget("brand", brand.Id.ToString());
        context.AppendAudit(
            new AuditEntry(AuditActions.BrandRegistered, new AuditActor("operator", actor.AccountId!.Value.ToString()),
                target, AuditOutcome.Success)
            { Scope = target },
            time);
        await context.SaveChangesAsync(cancellationToken);
        return (await context.ToResponsesAsync([brand], inactivity, now, cancellationToken))[0];
    }
}

internal sealed class RegisterBrandEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(BrandResponses.Path,
                async (RegisterBrandCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(
                        brand => TypedResults.Created($"{ApiExtensions.BasePath}{BrandResponses.Path}/{brand.Id}", brand)))
            .RequirePermission(Permissions.BrandManage)
            .Produces<BrandResponse>(StatusCodes.Status201Created)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("RegisterBrand")
            .WithTags("Admin");
}
