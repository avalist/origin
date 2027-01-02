using Microsoft.AspNetCore.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.ReturnFromProvider;

internal sealed record ReturnFromProviderCommand(ProviderAccount Account) : ICommand<Result<ProviderReturn>>;

internal enum ProviderOutcome
{
    SignedIn,

    /// <summary>No account has it. The person now decides what to do with it.</summary>
    NotKnown,

    BelongsToAnother
}

/// <param name="token">Of the new session. A class, so that no generated text shows it.</param>
internal sealed class ProviderReturn(ProviderOutcome outcome, string? token = null)
{
    public ProviderOutcome Outcome => outcome;

    public string? Token => token;
}

/// <summary>Signs in to an account that has this provider account. It never opens an account or connects anything.</summary>
internal sealed class ReturnFromProviderCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, IHttpContextAccessor accessor, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<ReturnFromProviderCommand, Result<ProviderReturn>>
{
    public async Task<Result<ProviderReturn>> Handle(ReturnFromProviderCommand request, CancellationToken cancellationToken)
    {
        var current = await sessions.FindAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.LockConsumerAsync(request.Account, cancellationToken) is not { } consumerId)
            return new ProviderReturn(ProviderOutcome.NotKnown);
        if (current is not null && current.ConsumerId != consumerId)
            return new ProviderReturn(ProviderOutcome.BelongsToAnother);

        var token = await context.StartConsumerSessionAsync(
            consumerId, ConsumerCookie.Session.ReadHash(accessor.HttpContext!.Request), time.GetUtcNow(), cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.SignedIn);
        return new ProviderReturn(ProviderOutcome.SignedIn, token);
    }
}
