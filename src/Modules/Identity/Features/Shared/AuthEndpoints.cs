using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Identity.Infrastructure;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.Modules.Identity.Features.Shared;

internal static class AuthEndpoints
{
    public const string Path = "/admin/auth";

    public const string Tag = "Admin";

    /// <summary>For a request that checks a secret: limited per address, with its failures documented.</summary>
    public static RouteHandlerBuilder AsSecretCheck(this RouteHandlerBuilder builder) =>
        builder.RequireRateLimiting(AuthenticationSetup.AuthLimit).ProducesProblems(
            StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
            StatusCodes.Status403Forbidden, StatusCodes.Status429TooManyRequests);

    public static IHttpResult ToSessionResult(this Result<SessionStarted> result, HttpContext context) =>
        result.ToHttpResult(started =>
        {
            SessionCookie.Write(context.Response, started.Token);
            return TypedResults.Ok(new SessionStageResponse(SessionClaims.Name(started.Stage)));
        });
}
