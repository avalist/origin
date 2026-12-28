using System.Collections.Concurrent;
using System.Diagnostics.Metrics;

namespace Origin.BuildingBlocks.Outbox;

internal enum WorkOutcome
{
    Processed,
    Retried,
    Failed
}

/// <summary>What the worker did. The labels are module and outcome names, never stored values.</summary>
internal sealed class OutboxMetrics
{
    public const string MeterName = "Origin.Outbox";

    private readonly Counter<long> _items;
    private readonly ConcurrentDictionary<string, long> _oldestWaiting = new(StringComparer.Ordinal);

    public OutboxMetrics(IMeterFactory factory)
    {
        var meter = factory.Create(MeterName);
        _items = meter.CreateCounter<long>("origin.work.items");
        meter.CreateObservableGauge("origin.work.oldest_waiting_age",
            () => _oldestWaiting.Select(item => new Measurement<long>(item.Value, new KeyValuePair<string, object?>("module", item.Key))), "s");
    }

    public void Ended(string module, WorkOutcome outcome, int count = 1)
    {
        if (count > 0)
        {
            _items.Add(count, new("module", module), new("outcome", outcome switch
            {
                WorkOutcome.Processed => "processed",
                WorkOutcome.Retried => "retried",
                _ => "failed"
            }));
        }
    }

    /// <summary>Zero when nothing waits.</summary>
    public void OldestWaiting(string module, long seconds) => _oldestWaiting[module] = seconds;
}
