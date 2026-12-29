using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.GetAgreement;

internal sealed record GetAgreementQuery : IQuery<AgreementResponse>;

/// <summary>
/// The current version. <c>Version</c> and <c>Fingerprint</c> are sent back to accept it. <c>AcceptedAt</c> is null
/// until the caller has accepted this version. An earlier owner's acceptance does not count.
/// </summary>
internal sealed record AgreementResponse(
    int Version, DateOnly Date, string Fingerprint, bool IsPlaceholder, string Text, DateTimeOffset? AcceptedAt);

internal sealed class GetAgreementQueryHandler(
    SellerDbContext context, AgreementVersions versions, IBrandContext caller, IActorContext actor)
    : IQueryHandler<GetAgreementQuery, AgreementResponse>
{
    public async Task<AgreementResponse> Handle(GetAgreementQuery request, CancellationToken cancellationToken)
    {
        var current = versions.Current;
        var acceptedAt = await context.AgreementAcceptances
            .Where(row => row.BrandId == caller.BrandId && row.AgreementVersion == current.Number
                && row.AccountId == actor.AccountId)
            .Select(row => (DateTimeOffset?)row.AcceptedAt)
            .SingleOrDefaultAsync(cancellationToken);
        return new(current.Number, current.Date, current.Fingerprint, current.IsPlaceholder, current.Text, acceptedAt);
    }
}

internal sealed class GetAgreementEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/brand/agreement",
                async (ISender sender, CancellationToken cancellationToken) =>
                    TypedResults.Ok(await sender.Send(new GetAgreementQuery(), cancellationToken)))
            .RequireBrandOwner()
            .ProducesProblems(StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden)
            .WithName("GetAgreement")
            .WithTags("Brand");
}
