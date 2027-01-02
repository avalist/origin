using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Identity.Domain;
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
    IdentityDbContext context, ConsumerCodeSteps codes, PendingProviders pendings, SecurityMetrics metrics)
    : ICommandHandler<RequestConsumerCodeCommand, Result<BrowserToken>>
{
    public async Task<Result<BrowserToken>> Handle(RequestConsumerCodeCommand request, CancellationToken cancellationToken)
    {
        if (request.WithProvider && pendings.Find() is null)
            return ConsumerError.ProviderAttemptEnded();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var added = await codes.AddAsync(
            Consumer.NormalizeEmail(request.Email), request.WithProvider, consumerId: null, cancellationToken);
        if (added.IsFailure)
            return added;

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        metrics.Consumer(ConsumerStep.CodeRequested);
        return added;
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
            .RequireEmailCodes()
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict,
                StatusCodes.Status429TooManyRequests)
            .WithName("RequestConsumerCode")
            .WithTags(ConsumerEndpoints.Tag);
}
