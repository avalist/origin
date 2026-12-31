using System.Diagnostics.Metrics;

namespace Origin.Modules.Reporting.Infrastructure;

/// <summary>Counts what went wrong while counting visitors. The label comes from a fixed list.</summary>
internal sealed class MarketingMetrics(IMeterFactory factory)
{
    private readonly Counter<long> _failures =
        factory.Create("Origin.Reporting").CreateCounter<long>("origin.marketing.failures");

    /// <summary>The stage control gave no answer, so one fact was not counted.</summary>
    public void GateFailed() => Add("gate", 1);

    /// <summary>One fact was counted, but not that this consumer engaged with the brand this month.</summary>
    public void PairFailed() => Add("pair", 1);

    /// <summary>One attempt to save totals failed. They are kept for the next one.</summary>
    public void SaveFailed() => Add("save", 1);

    /// <summary>These facts were counted but will never be saved, or nobody can tell whether they were.</summary>
    public void Lost(long count) => Add("lost", count);

    private void Add(string step, long count) => _failures.Add(count, new KeyValuePair<string, object?>("step", step));
}
