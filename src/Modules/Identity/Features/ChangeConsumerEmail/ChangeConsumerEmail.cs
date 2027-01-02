using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Npgsql;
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

namespace Origin.Modules.Identity.Features.ChangeConsumerEmail;

/// <summary>It has no validator, because every code that is not right gets the same answer.</summary>
internal sealed record ChangeConsumerEmailCommand(string? Code) : ICommand<Result>
{
    // The generated text of a record would put the code into logs.
    public override string ToString() => nameof(ChangeConsumerEmailCommand);
}

/// <summary>
/// Gives the account the address to which the code went, and tells the earlier one. Other sessions stay signed in.
/// </summary>
internal sealed class ChangeConsumerEmailCommandHandler(
    IdentityDbContext context, ConsumerSessions sessions, ConsumerCodeSteps codes, IActivityGate activities,
    RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<ChangeConsumerEmailCommand, Result>
{
    public async Task<Result> Handle(ChangeConsumerEmailCommand request, CancellationToken cancellationToken)
    {
        var session = await sessions.GetAsync(cancellationToken);
        // Asked before the code, so that it costs no try.
        if (!session.IsFresh(time.GetUtcNow()))
            return Result.Failure(ConsumerError.NotFresh());
        if (await codes.TakeTryAsync(request.Code, session.ConsumerId, cancellationToken) is not { } code)
            return Result.Failure(codes.Refused());

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var locked = await context.LockFreshConsumerAsync(session, time.GetUtcNow(), cancellationToken);
        if (locked.IsFailure)
            return locked;
        var allowed = await activities.CheckAsync(Activity.ConsumerAccounts, brandId: null, cancellationToken);
        if (allowed.IsFailure)
            return allowed;
        if (!await codes.UseAsync(code, cancellationToken))
            return Result.Failure(codes.Refused());

        // Only now, because whoever entered the code has proved that the address is theirs.
        if (await context.Consumers.AnyAsync(row => row.Email == code.Email && row.Id != session.ConsumerId, cancellationToken))
            return Result.Failure(ConsumerError.EmailTaken());

        var consumer = context.Consumers.Where(row => row.Id == session.ConsumerId);
        var earlier = await consumer.Select(row => row.Email).SingleAsync(cancellationToken);
        try
        {
            await consumer.ExecuteUpdateAsync(row => row.SetProperty(value => value.Email, code.Email), cancellationToken);
        }
        catch (PostgresException exception) when (exception.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // Another account got it at the same moment.
            return Result.Failure(ConsumerError.EmailTaken());
        }

        if (earlier is not null && earlier != code.Email)
            context.AddNotice(ConsumerNotice.EmailChanged, earlier, recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class ChangeConsumerEmailEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{ConsumerEndpoints.Path}/email/verify",
                async (ChangeConsumerEmailCommand command, ISender sender, HttpContext context, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() =>
                    {
                        ConsumerCookie.Code.Delete(context.Response);
                        return TypedResults.NoContent();
                    }))
            .RequireConsumer()
            .RequireRateLimiting(AuthenticationSetup.ConsumerLimit)
            .RequireEmailCodes()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict, StatusCodes.Status429TooManyRequests)
            .WithName("ChangeConsumerEmail")
            .WithTags(ConsumerEndpoints.Tag);
}
