using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Identity.Infrastructure;

internal sealed class ConsumerContext(ConsumerSessions sessions) : IConsumerContext
{
    public async Task<Guid?> FindIdAsync(CancellationToken cancellationToken)
    {
        if (await sessions.FindAsync(cancellationToken) is not { } session)
            return null;

        await sessions.RecordUseAsync(session, cancellationToken);
        return session.ConsumerId;
    }
}
