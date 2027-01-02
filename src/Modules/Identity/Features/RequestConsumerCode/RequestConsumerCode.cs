using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Consumers;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Identity.Domain;
using Origin.Modules.Identity.Features.DeleteConsumerMail;
using Origin.Modules.Identity.Features.Shared;
using Origin.Modules.Identity.Infrastructure;
using Origin.Modules.Identity.Infrastructure.Persistence;

namespace Origin.Modules.Identity.Features.RequestConsumerCode;

/// <param name="WithProvider">
/// Whether the person goes on with the provider with which they came back. Otherwise that attempt ends, so that one left
/// on a shared device never joins the account of somebody else.
/// </param>
internal sealed record RequestConsumerCodeCommand(string Email, bool WithProvider = false) : ICommand<Result<BrowserToken>>
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(RequestConsumerCodeCommand);
}

/// <summary>Goes only into the cookie. A class, so that no generated text shows it.</summary>
internal sealed class BrowserToken(string value)
{
    public string Value => value;
}

internal sealed class RequestConsumerCodeValidator : AbstractValidator<RequestConsumerCodeCommand>
{
    public RequestConsumerCodeValidator() =>
        RuleFor(command => command.Email).OneEmailAddress(Consumer.EmailLength);
}

/// <summary>
/// Sends a code to any address, in the same way with and without an account. The worker decides later whether the email
/// goes out.
/// </summary>
internal sealed class RequestConsumerCodeCommandHandler(
    IdentityDbContext context, ConsumerCodes codes, PendingProviders pendings, IHttpContextAccessor accessor,
    RecoverySettings recovery, SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<RequestConsumerCodeCommand, Result<BrowserToken>>
{
    public async Task<Result<BrowserToken>> Handle(RequestConsumerCodeCommand request, CancellationToken cancellationToken)
    {
        if (request.WithProvider && pendings.Find() is null)
            return ConsumerError.ProviderAttemptEnded();

        var email = Consumer.NormalizeEmail(request.Email);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        // Requests for one address run one after the other, so that none is missed by the count.
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"identity.consumer_codes:" + email}, 0))", cancellationToken);

        var now = time.GetUtcNow();
        var hourAgo = now.AddHours(-1);
        var dayAgo = now.AddDays(-1);
        var sent = context.ConsumerCodes.Where(row => row.Email == email);
        if (await sent.CountAsync(row => row.CreatedAt > hourAgo, cancellationToken) >= ConsumerCode.HourLimit
            || await sent.CountAsync(row => row.CreatedAt > dayAgo, cancellationToken) >= ConsumerCode.DayLimit)
        {
            metrics.Consumer(ConsumerStep.CodeLimited);
            return ConsumerError.CodeLimit();
        }

        if (ConsumerCookie.Code.ReadHash(accessor.HttpContext!.Request) is { } browser)
        {
            // Ended and not deleted, because the limit counts it.
            await context.ConsumerCodes.Where(row => row.BrowserHash == browser && row.ExpiresAt > now)
                .ExecuteUpdateAsync(row => row.SetProperty(value => value.ExpiresAt, now), cancellationToken);
        }

        var (token, code) = ConsumerCode.Create(email, codes.Create(), now, request.WithProvider);
        context.Add(code);
        context.AppendEvent(new ConsumerMailRequested(code.Id), recovery, time);
        context.AppendEvent(new ConsumerMailDue(code.Id), recovery, time, now + ConsumerCode.Retention);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.CodeRequested);
        return new BrowserToken(token);
    }
}

internal sealed class RequestConsumerCodeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/sign-in/code",
                async (RequestConsumerCodeCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(token =>
                    {
                        ConsumerCookie.Code.Write(context.Response, token.Value);
                        if (!command.WithProvider)
                            ConsumerCookie.Provider.DeleteIfSent(context);
                        return TypedResults.Accepted((string?)null);
                    }))
            .AllowAnonymous()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict,
                StatusCodes.Status429TooManyRequests)
            .WithName("RequestConsumerCode")
            .WithTags(ConsumerEndpoints.Tag);
}
