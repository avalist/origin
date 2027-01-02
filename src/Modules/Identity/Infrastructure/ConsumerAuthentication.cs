using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>
/// Signs in consumers, for endpoints with <c>RequireConsumer</c> only. Its claim is none of <see cref="SessionClaims"/>,
/// so that no policy of the portals can accept it.
/// </summary>
internal sealed class ConsumerAuthentication(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    ConsumerSessions sessions, SecurityMetrics metrics)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Consumer";

    /// <summary>The ID of the signed-in consumer.</summary>
    public const string ConsumerClaim = "origin:consumer";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (await sessions.FindAsync(Context.RequestAborted) is not { } session)
            return AuthenticateResult.NoResult();
        // Also for reading the session, because the storefront does that only when the consumer opens a page.
        await sessions.RecordUseAsync(session, Context.RequestAborted);

        var identity = new ClaimsIdentity([new Claim(ConsumerClaim, session.ConsumerId.ToString())], SchemeName);
        return AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        metrics.Denied(DenialReason.Unauthenticated);
        return Result.Failure(SignInError.SessionEnded()).ToHttpResult(() => TypedResults.Ok()).ExecuteAsync(Context);
    }
}
