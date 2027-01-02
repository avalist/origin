using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.ReturnFromProvider;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using IResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.Modules.Identity.Features.StartProvider;

/// <summary>Sends the browser to a provider. The authentication handler of the provider does the work.</summary>
internal sealed class StartProviderEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{ConsumerEndpoints.Path}/providers/{{provider}}/start", StartAsync)
            .AllowAnonymous()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .Produces(StatusCodes.Status302Found)
            .ProducesProblems(StatusCodes.Status404NotFound, StatusCodes.Status429TooManyRequests)
            .WithName("StartConsumerProvider")
            .WithTags(ConsumerEndpoints.Tag);

    private static async Task<IResult> StartAsync(
        string provider, ConsumerProviders providers, IAuthenticationSchemeProvider schemes, HttpContext context)
    {
        if (!providers.IsOffered(provider))
            return Result.Failure(ConsumerError.ProviderUnknown()).ToHttpResult(() => TypedResults.Ok());

        var scheme = ConsumerProviders.Scheme(provider);
        try
        {
            await context.ChallengeAsync(scheme);
        }
        catch (Exception exception) when (!context.Response.HasStarted
            && exception is InvalidOperationException or HttpRequestException or IOException or TaskCanceledException
            && !context.RequestAborted.IsCancellationRequested)
        {
            // The handler reads the addresses and keys of the provider first, and the provider can be down.
            ProviderEvents.Fail(context, (await schemes.GetSchemeAsync(scheme))!, exception);
        }

        return Results.Empty;
    }
}
