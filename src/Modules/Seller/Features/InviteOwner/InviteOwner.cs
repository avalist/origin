using System.Net.Mail;
using System.Text.Json.Serialization;
using FluentValidation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.InviteOwner;

/// <summary><c>Reason</c> is needed only if the brand has an owner.</summary>
internal sealed record InviteOwnerCommand(string Email, string? Reason = null) : ICommand<Result<IssuedInvitation>>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    // The generated text of a record would put the address into logs.
    public override string ToString() => nameof(InviteOwnerCommand);
}

internal sealed record IssuedInvitation(Guid Id, DateTimeOffset ExpiresAt);

internal sealed class InviteOwnerValidator : AbstractValidator<InviteOwnerCommand>
{
    public InviteOwnerValidator()
    {
        RuleFor(command => command.Email)
            .Must(value => value?.Trim() is { Length: > 0 and <= Invitation.EmailLength } email
                && !email.Any(character => char.IsControl(character) || char.IsWhiteSpace(character))
                && MailAddress.TryCreate(email, out var address) && address.Address == email)
            .WithErrorCode("email_invalid").WithMessage("Give one email address.");
        RuleFor(command => command.Reason)
            .Must(value => value is null
                || (value.Trim() is { Length: >= 10 and <= Invitation.ReasonLength } reason && !reason.Any(char.IsControl)))
            .WithErrorCode("reason_invalid").WithMessage("Give a reason of 10 to 300 characters on one line.");
    }
}

internal sealed class InviteOwnerCommandHandler(
    SellerDbContext context, InvitationChanges changes, IActivityGate activities, IActorContext actor,
    TimeProvider time)
    : ICommandHandler<InviteOwnerCommand, Result<IssuedInvitation>>
{
    public async Task<Result<IssuedInvitation>> Handle(InviteOwnerCommand request, CancellationToken cancellationToken)
    {
        if (!await context.Brands.AnyAsync(row => row.Id == request.BrandId, cancellationToken))
            return BrandError.Unknown();
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed.Errors[0];

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);

        var email = request.Email.Trim();
        // The same as Identity's normalization of account addresses.
        var normalized = email.Normalize().ToUpperInvariant();
        if (await context.Invitations.AnyAsync(
                row => row.BrandId == request.BrandId && row.Status == InvitationStatus.Pending
                    && (row.Role == BrandRoles.Owner || row.NormalizedEmail == normalized),
                cancellationToken))
            return InvitationError.Pending();

        var hasOwner = await context.Memberships.AnyAsync(
            row => row.BrandId == request.BrandId && row.Role == BrandRoles.Owner && row.EndedAt == null,
            cancellationToken);
        var reason = hasOwner ? request.Reason?.Trim() : null;
        if (hasOwner && reason is null)
            return InvitationError.ReasonRequired();

        var now = time.GetUtcNow();
        var invitation = new Invitation
        {
            Id = Guid.CreateVersion7(now),
            BrandId = request.BrandId,
            Role = BrandRoles.Owner,
            Email = email,
            NormalizedEmail = normalized,
            Rights = [],
            TokenHash = [],
            Status = InvitationStatus.Pending,
            InvitedBy = actor.AccountId!.Value,
            Reason = reason,
            CreatedAt = now
        };
        changes.Issue(invitation);
        context.Add(invitation);
        changes.Audit(AuditActions.InvitationIssued, invitation);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new IssuedInvitation(invitation.Id, invitation.ExpiresAt);
    }
}

internal sealed class InviteOwnerEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{BrandResponses.Path}/{{id:guid}}/owner-invitations",
                async (Guid id, InviteOwnerCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id }, cancellationToken))
                        .ToHttpResult(issued => TypedResults.Created((string?)null, issued)))
            .RequirePermission(Permissions.BrandManage)
            .Produces<IssuedInvitation>(StatusCodes.Status201Created)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("InviteOwner")
            .WithTags("Admin");
}
