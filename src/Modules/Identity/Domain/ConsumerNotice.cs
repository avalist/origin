namespace Origin.Modules.Identity.Domain;

/// <summary>
/// A last message to an address that no account has any more. It names no account, and is deleted once it was sent, or
/// after a day.
/// </summary>
internal sealed class ConsumerNotice
{
    public const string EmailChanged = "email_changed";

    public const string AccountDeleted = "account_deleted";

    /// <summary>How long the address is kept if the message cannot be sent.</summary>
    public static readonly TimeSpan Retention = TimeSpan.FromDays(1);

    public required Guid Id { get; init; }

    public required string Kind { get; init; }

    public required string Address { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
