namespace Origin.Modules.Notification.Domain;

/// <summary>
/// The email for one notice, or for one issue of an invitation. It holds no address: that is looked up just before
/// sending.
/// </summary>
internal sealed class NoticeEmail
{
    public required Guid Id { get; init; }
    public Guid? NoticeId { get; init; }
    public Guid? InvitationId { get; init; }
    public int? IssueNumber { get; init; }

    /// <summary>
    /// Set if nothing was to be sent: the operator was no longer active, the invitation had ended or been replaced,
    /// or email was off when the invitation was issued.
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
