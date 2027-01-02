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

namespace Origin.Modules.Identity.Features.OpenConsumerAccount;

/// <param name="WithoutEmail">
/// Opens the account without the email that the provider confirmed, such as because that one already has an account.
/// </param>
internal sealed record OpenConsumerAccountCommand(bool WithoutEmail = false) : ICommand<Result<OpenedAccount>>;

/// <summary>A class, so that no generated text shows the token.</summary>
internal sealed class OpenedAccount(string token)
{
    public string Token => token;
}

/// <summary>Opens an account for the provider with which this browser came back, and signs in to it.</summary>
internal sealed class OpenConsumerAccountCommandHandler(
    IdentityDbContext context, PendingProviders pendings, IActivityGate activities, IHttpContextAccessor accessor,
    SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<OpenConsumerAccountCommand, Result<OpenedAccount>>
{
    public async Task<Result<OpenedAccount>> Handle(OpenConsumerAccountCommand request, CancellationToken cancellationToken)
    {
        if (pendings.Find() is not { } account)
            return ConsumerError.ProviderAttemptEnded();

        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        var now = time.GetUtcNow();
        var id = Guid.CreateVersion7(now);
        var email = request.WithoutEmail ? null : account.Email;
        // A failure leaves the transaction without a commit, so no account stays behind.
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (await context.Database.ExecuteSqlAsync(
                $"""
                INSERT INTO identity.consumers (id, email, created_at) VALUES ({id}, {email}, {now})
                ON CONFLICT (email) DO NOTHING
                """, cancellationToken) == 0)
            return ConsumerError.EmailTaken();
        if (!await context.AddLoginAsync(id, account, now, cancellationToken))
            return ConsumerError.ProviderTaken();

        var token = await context.StartConsumerSessionAsync(
            id, ConsumerCookie.Session.ReadHash(accessor.HttpContext!.Request), now, cancellationToken);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.Opened);
        metrics.Consumer(ConsumerStep.SignedIn);
        return new OpenedAccount(token);
    }
}

internal sealed class OpenConsumerAccountEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/accounts",
                async (OpenConsumerAccountCommand? command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command ?? new OpenConsumerAccountCommand(), cancellationToken)).ToHttpResult(opened =>
                    {
                        ConsumerCookie.Session.Write(context.Response, opened.Token);
                        ConsumerCookie.Provider.Delete(context.Response);
                        return TypedResults.Created((string?)null);
                    }))
            .AllowAnonymous()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .Produces(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict,
                StatusCodes.Status429TooManyRequests)
            .WithName("OpenConsumerAccount")
            .WithTags(ConsumerEndpoints.Tag);
}
