using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>Whether consumers can use codes by email. While they cannot, an email is no way to sign in.</summary>
internal sealed class ConsumerEmailCodes
{
    public const string Key = "ConsumerEmailCodes:Enabled";

    public bool Enabled { get; }

    /// <summary>Off unless set. Stops the host at startup if the value is neither true nor false.</summary>
    public ConsumerEmailCodes(IConfiguration configuration)
    {
        var value = configuration[Key];
        if (string.IsNullOrWhiteSpace(value))
            return;
        if (!bool.TryParse(value, out var enabled))
            throw new InvalidOperationException($"'{Key}' must be 'true' or 'false'.");
        Enabled = enabled;
    }
}

internal static class ConsumerEmailCodesExtensions
{
    /// <summary>
    /// Refuses requests while codes are off, before anything about codes is read or changed. Every endpoint that sends
    /// or checks a code needs it.
    /// </summary>
    public static RouteHandlerBuilder RequireEmailCodes(this RouteHandlerBuilder builder) =>
        builder.AddEndpointFilter((context, next) =>
                context.HttpContext.RequestServices.GetRequiredService<ConsumerEmailCodes>().Enabled
                    ? next(context)
                    : ValueTask.FromResult<object?>(
                        Result.Failure(ConsumerError.EmailCodesOff()).ToHttpResult(() => TypedResults.NoContent())))
            .ProducesProblems(StatusCodes.Status403Forbidden);
}
