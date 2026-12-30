using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Notification.Domain;
using Origin.Modules.Notification.Features.SendEmail;
using Origin.Modules.Notification.Infrastructure.Email;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Features.CreateNotices;

/// <summary>
/// Adds a notice for every active operator and, while email is on, an email that is sent as separate work. A failed
/// email therefore cannot affect the notices or the emails of others. Nothing is saved here.
/// </summary>
internal sealed class OperatorNotices(
    NotificationDbContext context, IOperatorDirectory operators, NoticeTemplates templates, EmailProvider email,
    RecoverySettings recovery, TimeProvider time)
{
    /// <param name="template">The key of the text.</param>
    /// <param name="activity">The code of the activity.</param>
    /// <param name="isForOneBrand">Whether it concerns one brand.</param>
    /// <param name="occurredAt">When the change happened.</param>
    /// <param name="eventId">The event that tells about it.</param>
    /// <param name="cancellationToken">Ends the work.</param>
    /// <param name="brandId">The brand to review, if there is something to review.</param>
    /// <param name="productId">The product of that brand to review, if the review is about one.</param>
    public async Task AddAsync(
        string template, string activity, bool isForOneBrand, DateTimeOffset occurredAt, Guid eventId,
        CancellationToken cancellationToken, Guid? brandId = null, Guid? productId = null)
    {
        var version = templates.Latest(template);
        foreach (var accountId in await operators.ListActiveAsync(cancellationToken))
        {
            var notice = new Notice
            {
                Id = Guid.CreateVersion7(),
                EventId = eventId,
                AccountId = accountId,
                TemplateKey = template,
                TemplateVersion = version,
                Activity = activity,
                IsForOneBrand = isForOneBrand,
                BrandId = brandId,
                ProductId = productId,
                OccurredAt = occurredAt
            };
            context.Add(notice);
            if (!email.IsOn)
                continue;

            var request = new NoticeEmail { Id = Guid.CreateVersion7(), NoticeId = notice.Id };
            context.Add(request);
            context.AppendEvent(new EmailRequested(request.Id), recovery, time);
        }
    }
}
