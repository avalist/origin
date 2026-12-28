using System.Text.Json;
using OpenTelemetry.Metrics;

namespace Origin.WebApi.IntegrationTests.Outbox;

internal sealed record WorkAlertCondition(string Metric, Dictionary<string, string> Attributes, long Threshold);

/// <summary>The synthetic rule for background work in ops/alerts. It fires when any one point reaches a threshold.</summary>
internal sealed record WorkAlertRule(IReadOnlyList<WorkAlertCondition> AnyOf)
{
    public static WorkAlertRule Load() => JsonSerializer.Deserialize<WorkAlertRule>(
        File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "failed-background-work.json")), JsonSerializerOptions.Web)!;

    public bool Fires(IEnumerable<MetricSnapshot> metrics) => AnyOf.Any(condition => Points(metrics, condition.Metric)
        .Any(point => condition.Attributes.All(attribute => point.Tags.GetValueOrDefault(attribute.Key) == attribute.Value)
            && point.Value >= condition.Threshold));

    /// <summary>For example <c>failed 1, processed 3</c>. Fails if a label is not one of the fixed ones.</summary>
    public static string Counts(IEnumerable<MetricSnapshot> metrics) => string.Join(", ", Points(metrics, "origin.work.items")
        .Select(point =>
        {
            Assert.Equal(["module", "outcome"], point.Tags.Keys.Order(StringComparer.Ordinal));
            Assert.Equal("jobs", point.Tags["module"]);
            return point;
        })
        .GroupBy(point => point.Tags["outcome"], StringComparer.Ordinal)
        .OrderBy(group => group.Key, StringComparer.Ordinal)
        .Select(group => $"{group.Key} {group.Sum(point => point.Value)}"));

    private static List<(Dictionary<string, string> Tags, long Value)> Points(IEnumerable<MetricSnapshot> metrics, string name)
    {
        List<(Dictionary<string, string>, long)> points = [];
        foreach (var metric in metrics.Where(metric => metric.Name == name))
        {
            foreach (var point in metric.MetricPoints)
            {
                var tags = new Dictionary<string, string>();
                foreach (var tag in point.Tags)
                    tags[tag.Key] = tag.Value?.ToString() ?? "";
                points.Add((tags, metric.MetricType == MetricType.LongGauge ? point.GetGaugeLastValueLong() : point.GetSumLong()));
            }
        }

        return points;
    }
}
