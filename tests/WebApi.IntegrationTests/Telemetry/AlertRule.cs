using System.Text.Json;
using OpenTelemetry.Metrics;

namespace Origin.WebApi.IntegrationTests.Telemetry;

/// <summary>The synthetic rule in ops/alerts, evaluated against metrics exported with delta temporality.</summary>
internal sealed record AlertRule(
    string Metric, Dictionary<string, string> Attributes, long Threshold, int WindowSeconds, string OwnerRole, string Runbook)
{
    public static AlertRule Load() => JsonSerializer.Deserialize<AlertRule>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "r1.json")), JsonSerializerOptions.Web)!;

    public long Total(IEnumerable<MetricSnapshot> metrics) => Matching(metrics).Sum(point => point.Value);

    /// <summary>Whether any window of the rule's length reaches the threshold.</summary>
    public bool Fires(IEnumerable<MetricSnapshot> metrics)
    {
        var points = Matching(metrics);
        return points.Any(end => points
            .Where(point => point.Time <= end.Time && point.Time > end.Time.AddSeconds(-WindowSeconds))
            .Sum(point => point.Value) >= Threshold);
    }

    private List<(DateTimeOffset Time, long Value)> Matching(IEnumerable<MetricSnapshot> metrics)
    {
        var matching = new List<(DateTimeOffset, long)>();
        foreach (var metric in metrics.Where(metric => metric.Name == Metric))
        {
            foreach (var point in metric.MetricPoints)
            {
                var tags = new Dictionary<string, string>();
                foreach (var tag in point.Tags)
                    tags[tag.Key] = tag.Value?.ToString() ?? "";

                if (Attributes.All(attribute => tags.GetValueOrDefault(attribute.Key) == attribute.Value))
                    matching.Add((point.EndTime, point.GetSumLong()));
            }
        }

        return matching;
    }
}