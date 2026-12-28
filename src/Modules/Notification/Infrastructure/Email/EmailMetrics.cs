using System.Diagnostics.Metrics;

namespace Origin.Modules.Notification.Infrastructure.Email;

/// <summary>Counts finished attempts. The label comes from a fixed list.</summary>
internal sealed class EmailMetrics(IMeterFactory factory)
{
    private readonly Counter<long> _attempts =
        factory.Create("Origin.Notification").CreateCounter<long>("origin.email.attempts");

    public void Attempted(string result) => _attempts.Add(1, new KeyValuePair<string, object?>("result", result));
}
