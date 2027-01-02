using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Infrastructure.Persistence;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>Marks an endpoint whose requests do not keep a session alive.</summary>
[AttributeUsage(AttributeTargets.Class)]
internal sealed class NotActivityAttribute : Attribute;

/// <summary>
/// Reads the session, account and role from the database on every request, so that revoking any of them applies
/// to the next one.
/// </summary>
internal sealed class SessionAuthentication(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder,
    IdentityDbContext context, TimeProvider time)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "Session";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (ApiSecurityExtensions.IsConsumerRequest(Request))
            return AuthenticateResult.NoResult();

        var area = AuthArea.Of(Request).Audience;
        if (!Request.Cookies.TryGetValue(SessionCookie.Name(area), out var token) || string.IsNullOrEmpty(token))
            return AuthenticateResult.NoResult();

        var hash = SecretCode.Hash(token);
        var now = time.GetUtcNow();
        var session = await context.Sessions.AsNoTracking()
            .SingleOrDefaultAsync(row => row.TokenHash == hash, Context.RequestAborted);
        if (session is null || session.Audience != area || !session.IsUsable(now))
            return AuthenticateResult.NoResult();

        var account = await context.Users
            .Where(user => user.Id == session.AccountId && user.RevokedAt == null)
            .Select(user => new { user.TwoFactorEnabled })
            .SingleOrDefaultAsync(Context.RequestAborted);
        if (account is null)
            return AuthenticateResult.NoResult();

        List<Claim> claims =
        [
            new(SessionClaims.SessionId, session.Id.ToString()),
            new(SessionClaims.AccountId, session.AccountId.ToString()),
            new(SessionClaims.Stage, SessionClaims.Name(session.Stage))
        ];
        // Brand accounts hold no permission. What they may do in a brand is decided by the Seller module.
        if (area == SessionAudience.Admin && session.Stage == SessionStage.Active && await context.IsOperatorAsync(session.AccountId, Context.RequestAborted))
            claims.AddRange(Permissions.All.Select(permission => new Claim(Permissions.ClaimType, permission)));
        if (area == SessionAudience.Brand && session.Stage == SessionStage.Active)
        {
            claims.Add(new(BrandClaims.Account, session.AccountId.ToString()));
            // Read apart from the stage, so that a new way to reach an active session does not open sensitive rights.
            if (account.TwoFactorEnabled)
                claims.Add(new(BrandClaims.Authenticator, "true"));
        }

        if (session.ShouldRecordActivity(now) && Context.GetEndpoint()?.Metadata.GetMetadata<NotActivityAttribute>() is null)
        {
            await context.Sessions.Where(row => row.Id == session.Id).ExecuteUpdateAsync(
                row => row.SetProperty(value => value.LastActivityAt, now), Context.RequestAborted);
        }

        var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
        return AuthenticateResult.Success(new AuthenticationTicket(principal, SchemeName));
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        // Anonymous denials are only counted. Recording them would let anyone fill the audit table.
        Metrics.Denied(DenialReason.Unauthenticated);
        return WriteAsync(Error.Unauthorized("authentication_required", "Sign in to continue"));
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        // A session that has not finished signing in is not yet signed in.
        if (Context.User.FindFirstValue(SessionClaims.Stage) != SessionClaims.Name(SessionStage.Active))
        {
            await HandleChallengeAsync(properties);
            return;
        }

        Metrics.Denied(DenialReason.PermissionDenied);
        var account = Context.User.FindFirstValue(SessionClaims.AccountId)!;
        var route = (Context.GetEndpoint() as RouteEndpoint)?.RoutePattern.RawText;
        context.AppendAudit(
            new AuditEntry(AuditActions.AccessDenied, new AuditActor(AuthArea.Of(Request).AccountType, account),
                new AuditTarget("endpoint", route), AuditOutcome.Denied),
            time);
        await context.SaveChangesAsync(Context.RequestAborted);
        await WriteAsync(Error.Forbidden("permission_denied", "You do not have access"));
    }

    private SecurityMetrics Metrics => (SecurityMetrics)Context.RequestServices.GetService(typeof(SecurityMetrics))!;

    private Task WriteAsync(Error error) =>
        Result.Failure(error).ToHttpResult(() => TypedResults.Ok()).ExecuteAsync(Context);
}
