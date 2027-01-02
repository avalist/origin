using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.VerifyConsumerCode;

/// <summary>It has no validator, because every code that is not right gets the same answer.</summary>
internal sealed record VerifyConsumerCodeCommand(string? Code) : ICommand<Result<ConsumerSignedIn>>
{
    // The generated text of a record would put the code into logs.
    public override string ToString() => nameof(VerifyConsumerCodeCommand);
}

/// <summary>A class, so that no generated text shows the token.</summary>
/// <param name="connected">Whether the waiting provider was connected to the new account.</param>
internal sealed class ConsumerSignedIn(string token, bool opened, bool canConnect, bool connected)
{
    public string Token => token;

    public bool Opened => opened;

    public bool CanConnect => canConnect;

    public bool Connected => connected;
}

/// <param name="Opened">Whether the account is new.</param>
/// <param name="CanConnect">
/// Whether a provider waits for the person to decide if it is connected to this existing account.
/// </param>
internal sealed record ConsumerSignedInResponse(bool Opened, bool CanConnect);

internal sealed class VerifyConsumerCodeCommandHandler(
    IdentityDbContext context, ConsumerCodes codes, PendingProviders pendings, IActivityGate activities,
    IHttpContextAccessor accessor, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<VerifyConsumerCodeCommand, Result<ConsumerSignedIn>>
{
    public async Task<Result<ConsumerSignedIn>> Handle(VerifyConsumerCodeCommand request, CancellationToken cancellationToken)
    {
        if (await TakeTryAsync(request.Code?.Trim(), cancellationToken) is not { } code)
            return Refused();

        var now = time.GetUtcNow();
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.ConsumerCodes.Where(row => row.Id == code.Id && row.UsedAt == null && row.ExpiresAt > now)
                .ExecuteUpdateAsync(row => row.SetProperty(value => value.UsedAt, now), cancellationToken) == 0)
            return Refused();

        var consumerId = await context.LockConsumerAsync(code.Email, cancellationToken);
        var opened = false;
        if (consumerId is null)
        {
            var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
            if (allowed.IsFailure)
                return allowed.Errors[0];

            // Another code can open the same address at this moment. Its account then counts for both.
            opened = await context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO identity.consumers (id, email, created_at) VALUES ({Guid.CreateVersion7(now)}, {code.Email}, {now})
                ON CONFLICT (email) DO NOTHING
                """, cancellationToken) == 1;
            consumerId = await context.LockConsumerAsync(code.Email, cancellationToken);
        }

        // Gone again at the same moment.
        if (consumerId is null)
            return Refused();

        // Nothing is connected to an account that existed before. The person decides that on the next page.
        var pending = code.WithProvider ? pendings.Find() : null;
        var connected = opened && pending is not null
            && await context.AddLoginAsync(consumerId.Value, pending, now, cancellationToken);

        var token = await context.StartConsumerSessionAsync(
            consumerId.Value, ConsumerCookie.Session.ReadHash(accessor.HttpContext!.Request), now, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        if (opened)
            metrics.Consumer(ConsumerStep.Opened);
        metrics.Consumer(ConsumerStep.SignedIn);
        return new ConsumerSignedIn(token, opened, canConnect: !opened && pending is not null, connected);
    }

    /// <summary>
    /// The code of this browser if it was entered correctly. The try is counted before the check, in a statement of its
    /// own, so that guesses at the same moment cannot pass the limit and a wrong one stays counted.
    /// </summary>
    private async Task<ConsumerCode?> TakeTryAsync(string? entered, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(entered) || ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request) is not { } browser)
            return null;

        var now = time.GetUtcNow();
        var counted = await context.ConsumerCodes
            .Where(row => row.BrowserHash == browser && row.UsedAt == null && row.ExpiresAt > now
                && row.Tries < ConsumerCode.TryLimit)
            .ExecuteUpdateAsync(row => row.SetProperty(value => value.Tries, value => value.Tries + 1), cancellationToken);
        if (counted == 0)
            return null;

        var code = await context.ConsumerCodes.AsNoTracking()
            .SingleOrDefaultAsync(row => row.BrowserHash == browser, cancellationToken);
        return code is not null && codes.Matches(code.ProtectedCode, entered) ? code : null;
    }

    private Error Refused()
    {
        metrics.Consumer(ConsumerStep.CodeRefused);
        return SignInError.CodeInvalid();
    }
}

internal sealed class VerifyConsumerCodeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/sign-in/verify",
                async (VerifyConsumerCodeCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(signedIn =>
                    {
                        ConsumerCookie.Session.Write(context.Response, signedIn.Token);
                        ConsumerCookie.Code.Delete(context.Response);
                        if (signedIn.Connected)
                            ConsumerCookie.Provider.Delete(context.Response);
                        return TypedResults.Ok(new ConsumerSignedInResponse(signedIn.Opened, signedIn.CanConnect));
                    }))
            .AllowAnonymous()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .Produces<ConsumerSignedInResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status429TooManyRequests)
            .WithName("VerifyConsumerCode")
            .WithTags(ConsumerEndpoints.Tag);
}
