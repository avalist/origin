namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The email for one notice, for one issue of an invitation, for the owner of a brand, or for a consumer. It holds no address: that is
/// looked up just before sending.
/// </summary>
internal sealed class NoticeEmail
{
    public required Guid Id { get; init; }
    public Guid? NoticeId { get; init; }
    public Guid? InvitationId { get; init; }
    public int? IssueNumber { get; init; }

    /// <summary>Set, with the next two, for an email to whoever owns this brand when it is sent.</summary>
    public Guid? OwnerBrandId { get; init; }

    /// <summary>One of the keys in <see cref="OwnerTemplates"/>.</summary>
    public string? OwnerTemplate { get; init; }

    /// <summary>The event that the email is about.</summary>
    public Guid? SourceEventId { get; init; }

    /// <summary>What <see cref="Origin.BuildingBlocks.Consumers.IConsumerMail"/> knows the email by.</summary>
    public Guid? ConsumerMailId { get; init; }

    /// <summary>
    /// Set if nothing was to be sent: the operator was no longer active, the brand had no owner, the invitation or
    /// code had ended or been replaced, or email was off when the invitation or code was issued.
    /// </summary>
    public DateTimeOffset? SkippedAt { get; set; }
}

internal static class EmailAttemptResult
{
    /// <summary>The attempt never reported back, so the email may have been sent.</summary>
    public const string Started = "started";

    /// <summary>The mail server took the message. That does not mean that it reached anyone.</summary>
    public const string Accepted = "accepted";

    public const string Rejected = "rejected";
    public const string TemporaryFailure = "temporary_failure";

    /// <summary>The content was sent and no answer came, so the email may have been sent.</summary>
    public const string Unknown = "unknown";
}

internal sealed class EmailAttempt
{
    public required Guid Id { get; init; }
    public required Guid EmailId { get; init; }
    public required DateTimeOffset StartedAt { get; init; }
    public DateTimeOffset? EndedAt { get; private set; }
    public string Result { get; private set; } = EmailAttemptResult.Started;

    /// <summary>A fixed code. Never a server's reply, because that can repeat the address.</summary>
    public string? Code { get; private set; }

    public void End(string result, string code, DateTimeOffset now)
    {
        Result = result;
        Code = code;
        EndedAt = now;
    }
}
