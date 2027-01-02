using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Stages;
using IdentityDbContext = Origin.Modules.Identity.Infrastructure.Persistence.IdentityDbContext;

namespace Origin.Modules.Identity.Infrastructure;

internal sealed class ConsumerMailSource(
    IdentityDbContext context, ConsumerCodes codes, IActivityGate activities, TimeProvider time) : IConsumerMail
{
    public async Task<ConsumerMail?> FindAsync(Guid id, CancellationToken cancellationToken)
    {
        var code = await context.ConsumerCodes.AsNoTracking().SingleOrDefaultAsync(row => row.Id == id, cancellationToken);
        if (code?.IsUsable(time.GetUtcNow()) != true)
            return null;

        // While no account can be opened, a code would be of no use to an address without one. The page that asked for
        // it says this to everyone.
        if (!await context.Consumers.AnyAsync(row => row.Email == code.Email, cancellationToken)
            && (await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken)).IsFailure)
            return null;

        return new ConsumerMail
        {
            Address = code.Email,
            Code = codes.Decrypt(code.ProtectedCode),
            ExpiresAt = code.ExpiresAt
        };
    }
}
