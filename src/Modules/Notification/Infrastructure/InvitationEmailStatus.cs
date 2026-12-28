using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Invitations;
using Origin.Modules.Notification.Infrastructure.Persistence;

namespace Origin.Modules.Notification.Infrastructure;

internal sealed class InvitationEmailStatus(NotificationDbContext context) : IInvitationEmailStatus
{
    public async Task<IReadOnlyDictionary<(Guid InvitationId, int IssueNumber), string>> FindAsync(
        IReadOnlyCollection<Guid> invitationIds, CancellationToken cancellationToken)
    {
        var ids = invitationIds.ToArray();
        // An item that ends as worker_lost has no attempt that says so, which is why the outbox counts too.
        var rows = await context.Database.SqlQuery<Row>(
            $"""
            SELECT email.invitation_id, email.issue_number, CASE
                    WHEN EXISTS (SELECT 1 FROM notification.email_attempts attempt
                        WHERE attempt.email_id = email.id AND attempt.result = 'accepted') THEN 'accepted_by_server'
                    WHEN email.skipped_at IS NOT NULL THEN 'off'
                    WHEN item.failed_at IS NOT NULL THEN 'failed'
                    WHEN item.error_code IS NOT NULL THEN 'retrying'
                    ELSE 'waiting'
                END AS status
            FROM notification.emails email
            LEFT JOIN notification.outbox_messages item
                ON item.aggregate_id = email.id AND item.type = 'notification.email_requested.v1'
            WHERE email.invitation_id = ANY ({ids})
            """).ToListAsync(cancellationToken);
        return rows.ToDictionary(row => (row.InvitationId, row.IssueNumber), row => row.Status);
    }

    private sealed record Row(Guid InvitationId, int IssueNumber, string Status);
}
