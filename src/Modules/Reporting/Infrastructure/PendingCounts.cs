using Origin.Modules.Reporting.Domain;

namespace Origin.Modules.Reporting.Infrastructure;

/// <summary>The totals that this process has counted and not yet saved.</summary>
internal sealed class PendingCounts
{
    private readonly Lock _lock = new();
    private Dictionary<CountKey, long> _counts = [];

    public void AddOne(CountKey key)
    {
        lock (_lock)
            _counts[key] = _counts.GetValueOrDefault(key) + 1;
    }

    /// <summary>Hands over everything counted so far and starts again from nothing.</summary>
    public IReadOnlyDictionary<CountKey, long> Take()
    {
        lock (_lock)
        {
            var taken = _counts;
            _counts = [];
            return taken;
        }
    }
}
