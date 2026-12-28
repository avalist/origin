using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.SendEmail;

/// <summary>Holds only the ID of the email.</summary>
internal sealed record EmailRequested(Guid AggregateId) : IIntegrationEvent
{
    public static string EventType => "notification.email_requested.v1";

    public int AggregateVersion => 1;
}

/// <summary>
/// Sends one email at least once. A retry after an unknown result can send a second copy, with the same message ID.
/// </summary>
internal sealed class EmailRequestedHandler(
    NotificationDbContext context, IOperatorDirectory operators, NoticeTemplates templates, EmailProvider provider,
    EmailMetrics metrics, TimeProvider time)
    : IEventHandler<EmailRequested>
{
    public async Task HandleAsync(EmailRequested integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var email = await context.Emails.SingleOrDefaultAsync(row => row.Id == integrationEvent.AggregateId, cancellationToken)
            ?? throw new EventFailedException("email_not_found", permanent: true);
        // The worker can stop after the server took the message and before this event was marked as handled.
        if (await context.EmailAttempts.AnyAsync(
                row => row.EmailId == email.Id && row.Result == EmailAttemptResult.Accepted, cancellationToken))
            return;

        // Email was on when the notice was added.
        var sender = provider.Sender ?? throw new EventFailedException("email_off");
        var notice = await context.Notices.AsNoTracking().SingleAsync(row => row.Id == email.NoticeId, cancellationToken);
        if (await operators.FindActiveEmailAsync(notice.AccountId, cancellationToken) is not { } address)
        {
            email.SkippedAt = time.GetUtcNow();
            return;
        }

        // Saved before sending, so that an attempt which never reports back is visible.
        var attempt = new EmailAttempt { Id = Guid.CreateVersion7(), EmailId = email.Id, StartedAt = time.GetUtcNow() };
        context.Add(attempt);
        await context.SaveChangesAsync(cancellationToken);
        var message = EmailMessage.For(email.Id, address, templates.Write(notice));

        await delivery.EnsureLeaseAsync(cancellationToken);
        var outcome = await sender.SendAsync(message, cancellationToken);

        attempt.End(outcome.Result, outcome.Code, time.GetUtcNow());
        metrics.Attempted(outcome.Result);
        // The result is a fact, so it is saved even if the time for this attempt has run out.
        await context.SaveChangesAsync(CancellationToken.None);
        if (outcome.Result != EmailAttemptResult.Accepted)
            throw new EventFailedException(outcome.Code, permanent: outcome.Result == EmailAttemptResult.Rejected);
    }
}
