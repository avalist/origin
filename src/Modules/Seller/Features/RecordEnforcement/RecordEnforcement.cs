using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Outbox;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.RecordEnforcement;

/// <summary>
/// <c>Kind</c> is <c>warning</c>, <c>restriction</c> or, for a brand, <c>termination</c>. <c>Target</c> is <c>brand</c>,
/// <c>product</c>, <c>storefront</c> or <c>update</c>. <c>ProductId</c> belongs to a product only, and <c>UpdateId</c> to an
/// update only. The owner sees <c>Reason</c>, and only operators see <c>Note</c>.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record EnforcementRequest(
    string Kind, string Target, Guid? ProductId, string Reason, string Note, Guid? UpdateId = null);

internal sealed record RecordEnforcementCommand(
    Guid BrandId, string Kind, string Target, Guid? ProductId, string Reason, string Note, Guid? UpdateId = null)
    : ICommand<Result<EnforcementResponse>>;

internal sealed class RecordEnforcementValidator : AbstractValidator<RecordEnforcementCommand>
{
    public RecordEnforcementValidator()
    {
        RuleFor(command => command.Kind)
            .Must((command, kind) => EnforcementAction.IsPossible(kind, command.Target, command.ProductId, command.UpdateId))
            .WithErrorCode("enforcement_invalid")
            .WithMessage("Choose an action that this target can have, and a product or an update only for its own target.");
        RuleFor(command => command.Reason).OwnerReason();
        RuleFor(command => command.Note).Must(note => VerificationChanges.IsReason(note, EnforcementAction.NoteLength))
            .WithErrorCode("note_invalid")
            .WithMessage($"Give a note of {VerificationLimits.ShortestReason} to {EnforcementAction.NoteLength} characters.");
    }
}

/// <summary>Does not ask whether onboarding or publishing is allowed, so that a pause never keeps anything visible.</summary>
internal sealed class RecordEnforcementCommandHandler(
    SellerDbContext context, IPublishedProducts products, IBrandUpdates updates, IActorContext actor,
    RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<RecordEnforcementCommand, Result<EnforcementResponse>>
{
    public async Task<Result<EnforcementResponse>> Handle(
        RecordEnforcementCommand request, CancellationToken cancellationToken)
    {
        // Asked before the lock, so that it is not held while waiting for a second database connection. A product that was
        // published once stays known.
        var title = request.ProductId is { } productId
            ? await products.FindTitleAsync(request.BrandId, productId, cancellationToken)
            : null;
        var text = request.UpdateId is { } updateId
            ? await updates.FindTextAsync(request.BrandId, updateId, cancellationToken)
            : null;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockBrandAsync(request.BrandId, cancellationToken))
            return BrandError.Unknown();
        if (request.ProductId is not null && title is null)
            return EnforcementError.ProductUnknown();
        if (request.UpdateId is not null && text is null)
            return EnforcementError.UpdateUnknown();
        // A warning is never active, so there can be many.
        if (request.Kind != EnforcementKind.Warning
            && await context.EnforcementActions.Where(EnforcementAction.IsActive).AnyAsync(
                row => row.BrandId == request.BrandId && row.Kind == request.Kind && row.Target == request.Target
                    && row.ProductId == request.ProductId && row.UpdateId == request.UpdateId, cancellationToken))
            return EnforcementError.Exists();

        var now = time.GetUtcNow();
        var action = new EnforcementAction
        {
            Id = Guid.CreateVersion7(now),
            BrandId = request.BrandId,
            Kind = request.Kind,
            Target = request.Target,
            ProductId = request.ProductId,
            ProductTitle = title,
            UpdateId = request.UpdateId,
            UpdateText = text,
            Reason = request.Reason.Trim(),
            Note = request.Note.Trim(),
            CreatedBy = actor.AccountId!.Value,
            CreatedAt = now
        };
        context.Add(action);
        context.AuditByOperator(
            AuditActions.EnforcementRecorded, action.ToAuditTarget(), action.BrandId, actor, time,
            new AuditChanges("kind", "target").Add("kind", null, action.Kind).Add("target", null, action.Target));
        context.AppendEvent(action.ToChanged(), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return EnforcementResponse.Of(action);
    }
}

internal sealed class RecordEnforcementEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(EnforcementChanges.AdminPath,
                async (Guid id, EnforcementRequest body, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new RecordEnforcementCommand(
                            id, body.Kind, body.Target, body.ProductId, body.Reason, body.Note, body.UpdateId), cancellationToken))
                        .ToHttpResult(action => TypedResults.Created($"/api/v1/admin/brands/{id}/enforcement", action)))
            .RequirePermission(Permissions.EnforcementManage)
            .Produces<EnforcementResponse>(StatusCodes.Status201Created)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("RecordEnforcement")
            .WithTags("Admin");
}
