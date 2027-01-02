using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.DeleteConsumerMail;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.Shared;

/// <summary>Goes only into the cookie. A class, so that no generated text shows it.</summary>
internal sealed class BrowserToken(string value)
{
    public string Value => value;
}

/// <summary>
/// Sending and checking a code, which signing in and changing the email share. The account that changes its email is
/// null for signing in.
/// </summary>
internal sealed class ConsumerCodeSteps(
    IdentityDbContext context, ConsumerCodes codes, ConsumerAddressHashes hashes, IHttpContextAccessor accessor,
    RecoverySettings recovery, SecurityMetrics metrics, TimeProvider time)
{
    /// <summary>
    /// Adds a code for the address and ends the earlier one of this browser. Call it in a transaction, and save. Fails
    /// if the address got too many.
    /// </summary>
    public async Task<Result<BrowserToken>> AddAsync(
        string email, bool withProvider, Guid? consumerId, CancellationToken cancellationToken)
    {
        // Requests for one address run one after the other, so that none is missed by the count.
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"identity.consumer_codes:" + email}, 0))", cancellationToken);

        var now = time.GetUtcNow();
        var hourAgo = now.AddHours(-1);
        var dayAgo = now.AddDays(-1);
        // Not the codes themselves, because those go with the account that asked for them.
        var hash = await hashes.HashAsync(email, cancellationToken);
        var sent = context.ConsumerCodeCounts.Where(row => row.AddressHash == hash);
        if (await sent.CountAsync(row => row.CreatedAt > hourAgo, cancellationToken) >= ConsumerCode.HourLimit
            || await sent.CountAsync(row => row.CreatedAt > dayAgo, cancellationToken) >= ConsumerCode.DayLimit)
        {
            metrics.Consumer(ConsumerStep.CodeLimited);
            return ConsumerError.CodeLimit();
        }

        if (ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request) is { } browser)
        {
            await context.ConsumerCodes.Where(row => row.BrowserHash == browser && row.ExpiresAt > now)
                .ExecuteUpdateAsync(row => row.SetProperty(value => value.ExpiresAt, now), cancellationToken);
        }

        var (token, code) = ConsumerCode.Create(email, codes.Create(), now, withProvider, consumerId);
        context.Add(code);
        context.Add(new ConsumerCodeCount { Id = code.Id, AddressHash = hash, CreatedAt = now });
        context.AppendEvent(new ConsumerMailRequested(code.Id), recovery, time);
        context.AppendEvent(new ConsumerMailDue(code.Id), recovery, time, now + ConsumerCode.Retention);
        return new BrowserToken(token);
    }

    /// <summary>
    /// The code of this browser if it was entered correctly. The try is counted before the check, in a statement of its
    /// own, so that guesses at the same moment cannot pass the limit and a wrong one stays counted. Call it outside a
    /// transaction.
    /// </summary>
    public async Task<ConsumerCode?> TakeTryAsync(string? entered, Guid? consumerId, CancellationToken cancellationToken)
    {
        entered = entered?.Trim();
        if (string.IsNullOrEmpty(entered) || ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request) is not { } browser)
            return null;

        var now = time.GetUtcNow();
        var counted = await context.ConsumerCodes
            .Where(row => row.BrowserHash == browser && row.ConsumerId == consumerId && row.UsedAt == null
                && row.ExpiresAt > now && row.Tries < ConsumerCode.TryLimit)
            .ExecuteUpdateAsync(row => row.SetProperty(value => value.Tries, value => value.Tries + 1), cancellationToken);
        if (counted == 0)
            return null;

        var code = await context.ConsumerCodes.AsNoTracking()
            .SingleOrDefaultAsync(row => row.BrowserHash == browser, cancellationToken);
        return code is not null && codes.Matches(code.ProtectedCode, entered) ? code : null;
    }

    /// <summary>
    /// Uses the code. Returns false if it was used or replaced, or its account deleted, at the same moment. Call it
    /// after locking the account, as a deletion does, or the two could block each other.
    /// </summary>
    public async Task<bool> UseAsync(ConsumerCode code, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow();
        return await context.ConsumerCodes.Where(row => row.Id == code.Id && row.UsedAt == null && row.ExpiresAt > now)
            .ExecuteUpdateAsync(row => row.SetProperty(value => value.UsedAt, now), cancellationToken) == 1;
    }

    /// <summary>The same answer for every code that is not right.</summary>
    public Error Refused()
    {
        metrics.Consumer(ConsumerStep.CodeRefused);
        return SignInError.CodeInvalid();
    }
}
