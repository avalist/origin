using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Consumers;

/// <summary>There is an email to send to a consumer. It holds only the ID to ask <see cref="IConsumerMail"/> with.</summary>
public sealed record ConsumerMailRequested(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "identity.consumer_mail_requested.v1";

    public int AggregateVersion => 1;
}

/// <summary>A class and not a record, because the generated text of a record would put the address and code into logs.</summary>
public sealed class ConsumerMail
{
    public required string Address { get; init; }

    /// <summary>Six digits that sign in whoever asked for them.</summary>
    public required string Code { get; init; }

    public required DateTimeOffset ExpiresAt { get; init; }
}

/// <summary>Gives what an email to a consumer needs. The Identity module implements it.</summary>
public interface IConsumerMail
{
    /// <summary>
    /// Null if nothing is to be sent, for example because the code is over. Ask just before sending, and do not store
    /// or log the answer.
    /// </summary>
    Task<ConsumerMail?> FindAsync(Guid id, CancellationToken cancellationToken);
}
