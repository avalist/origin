using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

internal sealed class ConsumerMailSource(
    IdentityDbContext context, ConsumerCodes codes, IActivityGate activities, TimeProvider time) : IConsumerMail
{
    public async Task<ConsumerMail?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var code = await context.ConsumerCodes.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (code is null)
            return await FindNoticeAsync(id, cancellationToken);
        if (!code.IsUsable(time.GetUtcNow()))
            return null;

        // While no account can be opened, a code would be of no use to an address without one. The page that asked for
        // it says this to everyone.
        if (code.Purpose == ConsumerCode.SignIn
            && !await context.Consumers.AnyAsync(row => row.Email == code.Email, cancellationToken)
            && (await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken)).IsFailure)
            return null;

        return new ConsumerMail
        {
            Kind = ConsumerMailKind.Code,
            Address = code.Email,
            Code = codes.Decrypt(code.ProtectedCode),
            ExpiresAt = code.ExpiresAt
        };
    }

    public async Task SentAsync(Guid id, CancellationToken cancellationToken) =>
        await context.ConsumerNotices.Where(row => row.Id == id).ExecuteDeleteAsync(cancellationToken);

    private async Task<ConsumerMail?> FindNoticeAsync(Guid id, CancellationToken cancellationToken) =>
        await context.ConsumerNotices.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken) is { } notice
            ? new ConsumerMail
            {
                Kind = notice.Kind switch
                {
                    ConsumerNotice.EmailChanged => ConsumerMailKind.EmailChanged,
                    ConsumerNotice.AccountDeleted => ConsumerMailKind.AccountDeleted,
                    _ => throw new InvalidOperationException("Unknown kind of notice.")
                },
                Address = notice.Address
            }
            : null;
}
