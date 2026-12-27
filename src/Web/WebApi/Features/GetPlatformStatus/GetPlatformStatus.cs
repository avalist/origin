using Origin.BuildingBlocks.Modules;

namespace Origin.WebApi.Features.GetPlatformStatus;

/// <summary>Public identity of the API. It exposes no build, environment or dependency details.</summary>
internal sealed record PlatformStatusResponse(string Name, string ApiVersion);

internal sealed class GetPlatformStatusEndpoint : IEndpoint
{
    private static readonly PlatformStatusResponse Status = new("origin", "v1");

    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/platform/status", () => TypedResults.Ok(Status))
            .AllowAnonymous()
            .WithName("GetPlatformStatus")
            .WithTags("Platform");
}
