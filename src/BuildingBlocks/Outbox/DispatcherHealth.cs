using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// Healthy while the dispatcher keeps completing rounds. Every round uses the database, so this also covers an
/// unreachable database without a connection of its own.
/// </summary>
internal sealed class DispatcherHealth(TimeProvider time, IOptions<OutboxOptions> options) : IHealthCheck
{
    /// <summary>Longer than a slow round, so that a busy database does not look like a stopped loop.</summary>
    private static readonly TimeSpan Slack = TimeSpan.FromSeconds(30);

    // A timestamp of the last good round, or zero before the first one and after a failed one.
    private long _lastRound;

    public void RoundCompleted() => Volatile.Write(ref _lastRound, time.GetTimestamp());

    public void RoundFailed() => Volatile.Write(ref _lastRound, 0);

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var last = Volatile.Read(ref _lastRound);
        var healthy = last != 0 && time.GetElapsedTime(last) < options.Value.PollInterval + Slack;
        return Task.FromResult(healthy
            ? HealthCheckResult.Healthy()
            : HealthCheckResult.Unhealthy("The dispatcher has not completed a round."));
    }
}
