using System.Diagnostics;
using OpenTelemetry;

namespace Origin.ServiceDefaults;

/// <summary>
/// Keeps exception messages and SQL text out of exported spans. A span with an exception event cannot be edited,
/// so it is dropped and replaced by one holding only its parent, timing, error status, database system and SQLSTATE.
/// Register this before any exporter.
/// </summary>
internal sealed class SafeSpanProcessor : BaseProcessor<Activity>
{
    public const string SourceName = "Origin.SafeSpans";

    private static readonly ActivitySource Source = new(SourceName);

    public override void OnEnd(Activity data)
    {
        data.SetTag("db.query.text", null);
        data.SetTag("db.statement", null);

        if (data.Source.Name == SourceName || !data.Events.Any(item => item.Name == "exception"))
            return;

        data.ActivityTraceFlags &= ~ActivityTraceFlags.Recorded;

        var previous = Activity.Current;
        var parent = new ActivityContext(data.TraceId, data.ParentSpanId, ActivityTraceFlags.Recorded);
        using (var copy = Source.StartActivity(data.DisplayName, data.Kind, parent, startTime: data.StartTimeUtc))
        {
            copy?.SetTag("db.system.name", data.GetTagItem("db.system.name") ?? data.GetTagItem("db.system"))
                .SetTag("db.response.status_code", SqlState(data))
                .SetStatus(ActivityStatusCode.Error)
                .SetEndTime(data.StartTimeUtc + data.Duration);
        }

        Activity.Current = previous;
    }

    // Npgsql puts the SQLSTATE in the status description. Anything else there could be a message.
    private static string? SqlState(Activity data) =>
        data.StatusDescription is { Length: 5 } state && state.All(char.IsAsciiLetterOrDigit) ? state : null;
}