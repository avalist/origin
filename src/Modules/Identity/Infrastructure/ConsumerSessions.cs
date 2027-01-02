using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Origin.Modules.Identity.Domain;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

/// <summary>The consumer session of the current request. The database is read once, and only when somebody asks.</summary>
internal sealed class ConsumerSessions(IHttpContextAccessor accessor, IdentityDbContext context, TimeProvider time)
{
    private bool _isRead;
    private ConsumerSession? _session;

    /// <summary>Null if nobody is signed in.</summary>
    public async Task<ConsumerSession?> FindAsync(CancellationToken cancellationToken)
    {
        if (_isRead)
            return _session;

        if (accessor.HttpContext is { } http && ConsumerCookie.Session.ReadHash(http.Request) is { } hash)
        {
            var found = await context.ConsumerSessions.AsNoTracking()
                .SingleOrDefaultAsync(row => row.TokenHash == hash, cancellationToken);
            _session = found?.IsUsable(time.GetUtcNow()) == true ? found : null;
        }

        _isRead = true;
        return _session;
    }

    /// <summary>For an endpoint with <c>RequireConsumer</c>, which has already found the session.</summary>
    public async Task<ConsumerSession> GetAsync(CancellationToken cancellationToken) =>
        await FindAsync(cancellationToken) ?? throw new InvalidOperationException("The endpoint does not require a consumer.");

    public async Task RecordUseAsync(ConsumerSession session, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        if (session.ShouldRecordUse(now))
        {
            await context.ConsumerSessions.Where(row => row.Id == session.Id).ExecuteUpdateAsync(
                row => row.SetProperty(value => value.LastUsedAt, now), cancellationToken);
        }
    }
}
