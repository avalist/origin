using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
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

namespace Origin.Modules.Identity.Features.RequestEmailChange;

internal sealed record RequestEmailChangeCommand(string Email) : ICommand<Result<BrowserToken>>
{
    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(RequestEmailChangeCommand);
}

internal sealed class RequestEmailChangeValidator : AbstractValidator<RequestEmailChangeCommand>
{
    public RequestEmailChangeValidator() =>
        RuleFor(command => command.Email).OneEmailAddress(Consumer.EmailLength);
}

/// <summary>
/// Sends a code to the address that the account shall have. An address of another account gets one too, and the answer
/// does not say so.
/// </summary>
internal sealed class RequestEmailChangeCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, ConsumerCodeSteps codes, IActivityGate activities,
    SecurityMetrics metrics, TimeProvider time)
    : ICommandHandler<RequestEmailChangeCommand, Result<BrowserToken>>
{
    public async Task<Result<BrowserToken>> Handle(RequestEmailChangeCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockFreshConsumerAsync(session, time.GetUtcNow(), cancellationToken);
        if (locked.IsFailure)
            return locked.Errors[0];
        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        var added = await codes.AddAsync(
            Consumer.NormalizeEmail(request.Email), withProvider: false, session.ConsumerId, cancellationToken);
        if (added.IsFailure)
            return added;

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.CodeRequested);
        return added;
    }
}

internal sealed class RequestEmailChangeEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/email/code",
                async (RequestEmailChangeCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(token =>
                    {
                        ConsumerCookie.Code.Write(context.Response, token.Value);
                        return TypedResults.Accepted((string?)null);
                    }))
            .RequireConsumer()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .RequireEmailCodes()
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status429TooManyRequests)
            .WithName("RequestConsumerEmailChange")
            .WithTags(ConsumerEndpoints.Tag);
}
