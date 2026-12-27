using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Security;

namespace Origin.BuildingBlocks.Http;

/// <summary>The HTTP conventions shared by every business endpoint.</summary>
public static class ApiExtensions
{
    public const string BasePath = "/api/v1";

    public static IServiceCollection AddApiConventions(this IServiceCollection services)
    {
        // The web default also accepts numbers as strings, which exports integers as "number or string".
        services.ConfigureHttpJsonOptions(options => options.SerializerOptions.NumberHandling = JsonNumberHandling.Strict);
        // Development would otherwise throw where Production sets a status code. Use one path everywhere.
        services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false);
        services.AddMetrics().AddSingleton<SecurityMetrics>();
        return services.AddExceptionHandler<ExceptionHandler>();
    }

    /// <summary>Gives every failure an <see cref="ApiProblem"/> body. Call this before any other middleware.</summary>
    public static IApplicationBuilder UseApiProblems(this IApplicationBuilder app)
    {
        // The empty branch satisfies the middleware. AddProblemDetails would add a second error shape.
        app.UseExceptionHandler(_ => { });
        return app.UseStatusCodePages(context => ApiProblemFactory.WriteAsync(
            context.HttpContext,
            ApiProblemFactory.FromStatusCode(context.HttpContext, context.HttpContext.Response.StatusCode),
            context.HttpContext.RequestAborted));
    }

    /// <summary>Creates the versioned group that holds every business endpoint.</summary>
    public static RouteGroupBuilder MapApi(this IEndpointRouteBuilder endpoints) =>
        endpoints.MapGroup(BasePath).ProducesProblems(StatusCodes.Status500InternalServerError);

    /// <summary>Documents the failure statuses an endpoint can return.</summary>
    public static TBuilder ProducesProblems<TBuilder>(this TBuilder builder, params int[] statusCodes)
        where TBuilder : IEndpointConventionBuilder
    {
        ArgumentNullException.ThrowIfNull(statusCodes);
        foreach (var statusCode in statusCodes)
            builder.WithMetadata(new ProducesResponseTypeMetadata(statusCode, typeof(ApiProblem), [ApiProblem.ContentType]));

        return builder;
    }
}
