namespace Origin.Modules.Notification.Infrastructure.Email;

/// <summary>
/// One way to send email, registered under the name that <see cref="EmailOptions.Provider"/> selects. The rest of the
/// module knows nothing else about sending.
/// </summary>
internal interface IEmailSender
{
    /// <summary>
    /// Makes one attempt and reports how it ended instead of throwing. It must not log or return what the server
    /// said, because that can repeat the address.
    /// </summary>
    Task<EmailOutcome> SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

/// <param name="Result">One of the results in <see cref="Domain.EmailAttemptResult"/>.</param>
/// <param name="Code">A fixed code: lowercase letters, digits and underscores.</param>
internal sealed record EmailOutcome(string Result, string Code);
