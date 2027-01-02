using Origin.BuildingBlocks.Outbox;

namespace Origin.BuildingBlocks.Consumers;

/// <summary>There is an email to send to a consumer. It holds only the ID to ask <see cref="IConsumerMail"/> with.</summary>
public sealed record ConsumerMailRequested(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "identity.consumer_mail_requested.v1";

    public int AggregateVersion => 1;
}

public enum ConsumerMailKind
{
    Code,

    /// <summary>To the address that the account had before.</summary>
    EmailChanged,

    AccountDeleted
}

/// <summary>A class and not a record, because the generated text of a record would put the address and code into logs.</summary>
public sealed class ConsumerMail
{
    public required ConsumerMailKind Kind { get; init; }

    public required string Address { get; init; }

    /// <summary>Six digits that confirm the address for whoever asked for them. Set, with its end, for a code only.</summary>
    public string? Code { get; init; }

    public DateTimeOffset? ExpiresAt { get; init; }
}

/// <summary>Gives what an email to a consumer needs. The Identity module implements it.</summary>
public interface IConsumerMail
{
    /// <summary>
    /// Null if nothing is to be sent, for example because the code is over. Ask just before sending, and do not store
    /// or log the answer.
    /// </summary>
    Task<ConsumerMail?> FindAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// The mail server took the email, so an address that was kept only for it is deleted. Repeating it does nothing.
    /// </summary>
    Task SentAsync(Guid id, CancellationToken cancellationToken);
}
