using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Invitations;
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
    EmailMetrics metrics, IInvitationMail invitations, IBrandOwners owners, IConsumerMail consumers,
    TimeProvider time)
    : IEventHandler<EmailRequested>
{
    public async Task HandleAsync(EmailRequested integrationEvent, EventDelivery delivery, CancellationToken cancellationToken)
    {
        var email = await context.Emails.SingleOrDefaultAsync(row => row.Id == integrationEvent.AggregateId, cancellationToken)
            ?? throw new EventFailedException("email_not_found", permanent: true);
        // The worker can stop after the server took the message and before this event was marked as handled.
        if (await context.EmailAttempts.AnyAsync(
                row => row.EmailId == email.Id && row.Result == EmailAttemptResult.Accepted, cancellationToken))
        {
            await ReportSentAsync(email, cancellationToken);
            return;
        }

        // Email was on when the email was added.
        var sender = provider.Sender ?? throw new EventFailedException("email_off");
        if (await ComposeAsync(email, cancellationToken) is not { } message)
        {
            email.SkippedAt = time.GetUtcNow();
            return;
        }

        // Saved before sending, so that an attempt which never reports back is visible.
        var attempt = new EmailAttempt { Id = Guid.CreateVersion7(), EmailId = email.Id, StartedAt = time.GetUtcNow() };
        context.Add(attempt);
        await context.SaveChangesAsync(cancellationToken);

        await delivery.EnsureLeaseAsync(cancellationToken);
        var outcome = await sender.SendAsync(message, cancellationToken);

        attempt.End(outcome.Result, outcome.Code, time.GetUtcNow());
        metrics.Attempted(outcome.Result);
        // The result is a fact, so it is saved even if the time for this attempt has run out.
        await context.SaveChangesAsync(CancellationToken.None);
        if (outcome.Result != EmailAttemptResult.Accepted)
            throw new EventFailedException(outcome.Code, permanent: outcome.Result == EmailAttemptResult.Rejected);

        await ReportSentAsync(email, cancellationToken);
    }

    /// <summary>Lets the address of a last message to a consumer be deleted. If it fails, the retry does only this.</summary>
    private Task ReportSentAsync(NoticeEmail email, CancellationToken cancellationToken) =>
        email.ConsumerMailId is { } mailId ? consumers.SentAsync(mailId, cancellationToken) : Task.CompletedTask;

    /// <summary>Looks up the address now. Null if nothing is to be sent.</summary>
    private async Task<EmailMessage?> ComposeAsync(NoticeEmail email, CancellationToken cancellationToken)
    {
        if (email.OwnerBrandId is { } brandId)
        {
            return await owners.FindEmailAsync(brandId, cancellationToken) is { } address
                ? EmailMessage.For(email.Id, address, OwnerTemplates.Write(email.OwnerTemplate!))
                : null;
        }

        if (email.ConsumerMailId is { } mailId)
        {
            return await consumers.FindAsync(mailId, cancellationToken) is { } mail
                ? EmailMessage.For(email.Id, mail.Address, ConsumerTemplates.Write(mail))
                : null;
        }

        if (email.InvitationId is not { } invitationId)
        {
            var notice = await context.Notices.AsNoTracking().SingleAsync(row => row.Id == email.NoticeId, cancellationToken);
            return await operators.FindActiveEmailAsync(notice.AccountId, cancellationToken) is { } address
                ? EmailMessage.For(email.Id, address, templates.Write(notice))
                : null;
        }

        var found = await invitations.FindAsync(invitationId, email.IssueNumber!.Value, cancellationToken);
        return found.State switch
        {
            InvitationMailState.Ready => EmailMessage.For(
                email.Id, found.Mail!.Address, InvitationTemplates.Write(found.Mail), found.Mail.Link),
            InvitationMailState.Ended => null,
            InvitationMailState.Expired => throw new EventFailedException("invitation_expired", permanent: true),
            InvitationMailState.ActivityDenied => throw new EventFailedException("activity_unavailable"),
            InvitationMailState.OriginMissing => throw new EventFailedException("brand_origin_missing"),
            _ => throw new InvalidOperationException("Unknown invitation mail state.")
        };
    }
}
