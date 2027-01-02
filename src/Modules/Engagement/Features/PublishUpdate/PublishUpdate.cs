using System.Text.Json.Serialization;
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
using Origin.Modules.Engagement.Domain;
using Origin.Modules.Engagement.Features.Shared;
using Origin.Modules.Engagement.Infrastructure.Persistence;

namespace Origin.Modules.Engagement.Features.PublishUpdate;

/// <summary>Followers can read it at once. <c>ProductId</c> is a published product of the brand, or null.</summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record UpdateCreation([property: JsonRequired] string Text, Guid? ProductId = null);

internal sealed record PublishUpdateCommand(string Text, Guid? ProductId) : ICommand<Result<UpdateResponse>>;

internal sealed class PublishUpdateValidator : AbstractValidator<PublishUpdateCommand>
{
    public PublishUpdateValidator() => RuleFor(command => command.Text).UpdateText();
}

internal sealed class PublishUpdateHandler(
    EngagementDbContext context, UpdateAccess access, UpdateReader reader, TimeProvider time)
    : ICommandHandler<PublishUpdateCommand, Result<UpdateResponse>>
{
    public async Task<Result<UpdateResponse>> Handle(PublishUpdateCommand request, CancellationToken cancellationToken)
    {
        // Other modules are asked before the lock, so that it is not held while waiting for a second database connection.
        var allowed = await access.CheckWritingAsync(cancellationToken);
        if (allowed.IsFailure)
            return Result<UpdateResponse>.Failure(allowed.Errors);
        if (request.ProductId is { } productId && !await access.IsPublishedAsync(productId, cancellationToken))
            return EngagementError.ProductInvalid();

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.Database.ExecuteSqlAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({"engagement.updates:" + access.BrandId}, 0))", cancellationToken);
        // Read after the lock, so that whoever waited over midnight writes on the new day.
        var now = time.GetUtcNow();
        if (await context.CountUpdatesOfDayAsync(access.BrandId, now, cancellationToken) >= BrandUpdate.DailyLimit)
            return EngagementError.UpdateLimit();
        var update = new BrandUpdate
        {
            Id = Guid.CreateVersion7(now),
            BrandId = access.BrandId,
            Text = request.Text.Trim(),
            ProductId = request.ProductId,
            PublishedBy = access.AccountId,
            PublishedAt = now
        };
        context.Add(update);
        access.Audit("update.published", update);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return (await reader.DescribeAsync(access.BrandId, [update], cancellationToken))[0];
    }
}

internal sealed class PublishUpdateEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(UpdateAccess.Path,
                async (UpdateCreation body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new PublishUpdateCommand(body.Text, body.ProductId), cancellationToken)).ToHttpResult(
                        update => TypedResults.Created($"{ApiExtensions.BasePath}{UpdateAccess.Path}/{update.Id}", update)))
            .RequireBrandRight(BrandRights.StorefrontManage)
            .Produces<UpdateResponse>(StatusCodes.Status201Created)
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .WithName("PublishUpdate")
            .WithTags("Brand");
}
