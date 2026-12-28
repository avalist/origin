using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Stages;

namespace Origin.WebApi.IntegrationTests.ReferenceModule.Features.RunActivity;

/// <summary>Stand-ins for the real endpoints that will need an approved activity. None exists yet.</summary>
internal sealed class RunActivityEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var activity in Activity.All)
        {
            endpoints.MapGet($"/reference/activities/{activity.Code}", () => TypedResults.NoContent())
                .RequireActivity(activity);
        }

        // Here the brand is known only inside the handler.
        endpoints.MapGet("/reference/brands/{brandId:guid}/onboarding",
            async (Guid brandId, [FromServices] IActivityGate gate, CancellationToken cancellationToken) =>
                (await gate.CheckAsync(Activity.BrandOnboarding, brandId, cancellationToken))
                    .ToHttpResult(() => TypedResults.NoContent()));
    }
}
