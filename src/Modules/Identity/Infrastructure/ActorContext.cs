using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Identity.Infrastructure;

internal sealed class ActorContext(IHttpContextAccessor accessor) : IActorContext
{
    public Guid? AccountId => Read(SessionClaims.AccountId);

    public Guid? SessionId => Read(SessionClaims.SessionId);

    private Guid? Read(string type) =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirst(type)?.Value, out var id) ? id : null;
}
