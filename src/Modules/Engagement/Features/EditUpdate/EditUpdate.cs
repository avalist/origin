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

namespace Origin.Modules.Engagement.Features.EditUpdate;

/// <summary>
/// Replaces the text and the product. <c>Version</c> is the one that the caller saw. A product that the update names
/// already can stay after it stopped being published.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record UpdateReplacement(
    [property: JsonRequired] int Version, [property: JsonRequired] string Text, Guid? ProductId = null);

internal sealed record EditUpdateCommand(Guid Id, int Version, string Text, Guid? ProductId)
    : ICommand<Result<UpdateResponse>>;

internal sealed class EditUpdateValidator : AbstractValidator<EditUpdateCommand>
{
    public EditUpdateValidator() => RuleFor(command => command.Text).UpdateText();
}

internal sealed class EditUpdateHandler(
    EngagementDbContext context, UpdateAccess access, UpdateReader reader, TimeProvider time)
    : ICommandHandler<EditUpdateCommand, Result<UpdateResponse>>
{
    public async Task<Result<UpdateResponse>> Handle(EditUpdateCommand request, CancellationToken cancellationToken)
    {
        var allowed = await access.CheckWritingAsync(cancellationToken);
        if (allowed.IsFailure)
            return Result<UpdateResponse>.Failure(allowed.Errors);
        if (await context.ExistingUpdates(access.BrandId).AsTracking()
                .SingleOrDefaultAsync(row => row.Id == request.Id, cancellationToken) is not { } update)
            return EngagementError.UpdateUnknown();
        if (update.Version != request.Version)
            return EngagementError.UpdateChanged();
        if (request.ProductId is { } productId && productId != update.ProductId
            && !await access.IsPublishedAsync(productId, cancellationToken))
            return EngagementError.ProductInvalid();

        if (update.Edit(request.Text, request.ProductId, time.GetUtcNow()))
        {
            access.Audit("update.changed", update);
            try
            {
                await context.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateConcurrencyException)
            {
                // Edited or deleted since it was read here.
                return EngagementError.UpdateChanged();
            }
        }

        return (await reader.DescribeAsync(access.BrandId, [update], cancellationToken))[0];
    }
}

internal sealed class EditUpdateEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{UpdateAccess.Path}/{{id:guid}}",
                async (Guid id, UpdateReplacement body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new EditUpdateCommand(id, body.Version, body.Text, body.ProductId), cancellationToken))
                        .ToHttpResult(TypedResults.Ok))
            .RequireBrandRight(BrandRights.StorefrontManage)
            .Produces<UpdateResponse>()
            .ProducesProblems(StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized,
                StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("EditUpdate")
            .WithTags("Brand");
}
