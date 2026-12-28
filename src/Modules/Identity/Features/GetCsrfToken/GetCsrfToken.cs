using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Modules;
using Origin.Modules.Identity.Infrastructure;

namespace Origin.Modules.Identity.Features.GetCsrfToken;

internal sealed record CsrfTokenResponse(string Token);

// The token is part of HTTP handling only, so there is no query or handler behind it.
internal sealed class GetCsrfTokenEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints)
    {
        foreach (var area in AuthArea.All)
        {
            Map(endpoints, area);
        }
    }

    private static void Map(IEndpointRouteBuilder endpoints, AuthArea area) =>
        endpoints.MapGet($"{area.Path}/csrf", (IAntiforgery antiforgery, HttpContext context) =>
                TypedResults.Ok(new CsrfTokenResponse(antiforgery.GetAndStoreTokens(context).RequestToken!)))
            .AllowAnonymous()
            .WithName($"{area.NamePrefix}GetCsrfToken")
            .WithTags(area.Tag);
}
