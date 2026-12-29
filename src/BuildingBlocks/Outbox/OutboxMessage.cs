using System.Diagnostics;
using System.Text.Json;

namespace Origin.BuildingBlocks.Outbox;

/// <summary>
/// An event waiting in the publishing module's schema. The worker changes it only with the statements in
/// <see cref="OutboxStore"/>, which use the database clock.
/// </summary>
internal sealed class OutboxMessage
{
    private OutboxMessage()
    {
    }

    /// <summary>Also the event ID.</summary>
    public Guid Id { get; init; }

    public string Type { get; init; } = null!;
    public string Payload { get; init; } = null!;
    public Guid AggregateId { get; init; }
    public int AggregateVersion { get; init; }
    public DateTimeOffset OccurredAt { get; init; }

    /// <summary>An item from another period, or from none, is quarantined: it stays, and no worker takes it.</summary>
    public string? RecoveryPeriod { get; init; }

    public string? TraceParent { get; init; }
    public int Attempts { get; init; }
    public DateTimeOffset NextAttemptAt { get; init; }
    public Guid? LeaseId { get; init; }
    public DateTimeOffset? LeaseUntil { get; init; }
    public DateTimeOffset? ProcessedAt { get; init; }
    public DateTimeOffset? FailedAt { get; init; }

    /// <summary>A fixed code, sometimes with an exception type and SQLSTATE. Never an exception message.</summary>
    public string? ErrorCode { get; init; }

    public static OutboxMessage From<TEvent>(TEvent integrationEvent, string? recoveryPeriod, DateTimeOffset occurredAt,
        DateTimeOffset? notBefore = null)
        where TEvent : IIntegrationEvent => new()
        {
            Id = Guid.CreateVersion7(occurredAt),
            Type = TEvent.EventType,
            Payload = JsonSerializer.Serialize(integrationEvent, JsonSerializerOptions.Web),
            AggregateId = integrationEvent.AggregateId,
            AggregateVersion = integrationEvent.AggregateVersion,
            OccurredAt = occurredAt,
            NextAttemptAt = notBefore.GetValueOrDefault(),
            RecoveryPeriod = recoveryPeriod,
            TraceParent = Activity.Current is { IdFormat: ActivityIdFormat.W3C } activity ? activity.Id : null
        };
}

/// <summary>Says that a handler has finished with an event. Its key stops a second run from being saved.</summary>
internal sealed class HandlerReceipt
{
    public required Guid EventId { get; init; }
    public required string Handler { get; init; }
    public DateTimeOffset HandledAt { get; init; }
}
