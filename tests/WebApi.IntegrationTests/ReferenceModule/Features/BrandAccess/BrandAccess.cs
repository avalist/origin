using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.ReferenceModule.Infrastructure;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Features.BrandAccess;

/// <summary>Stand-ins for the brand endpoints of later slices: one for each rule, and one that reads brand data.</summary>
internal sealed class BrandAccessEndpoint : IEndpoint
{
    public const string Path = "/brand/reference";

    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet($"{Path}/member", () => TypedResults.NoContent()).RequireBrandMember();
        endpoints.MapGet($"{Path}/owner", () => TypedResults.NoContent()).RequireBrandOwner();
        foreach (var right in BrandRights.All)
            endpoints.MapGet($"{Path}/rights/{right}", () => TypedResults.NoContent()).RequireBrandRight(right);

        // The brand comes from the context, never from the request.
        endpoints.MapGet($"{Path}/notes/{{id:guid}}",
                async (Guid id, [FromServices] IBrandContext brand, [FromServices] ReferenceDbContext context,
                    CancellationToken cancellationToken) =>
                {
                    var text = await context.BrandNotes
                        .Where(row => row.BrandId == brand.BrandId && row.Id == id)
                        .Select(row => row.Text)
                        .SingleOrDefaultAsync(cancellationToken);
                    return text is null ? Results.NotFound() : Results.Text(text);
                })
            .RequireBrandMember();
    }
}
