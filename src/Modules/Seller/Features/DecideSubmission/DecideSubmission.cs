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

namespace Origin.Modules.Seller.Features.DecideSubmission;

/// <summary>
/// <c>Decision</c> is <c>approved</c>, <c>correction_required</c> or <c>rejected</c>. An approval can have
/// <c>EndsOn</c>, its last day in Thailand, and lasts as long as possible without it. The other two need
/// <c>Reason</c>, which the owner sees. <c>Version</c> is the one the operator saw.
/// </summary>
internal sealed record DecideSubmissionCommand(int Version, string Decision, string? Reason, DateOnly? EndsOn)
    : ICommand<Result>
{
    [JsonIgnore]
    public Guid BrandId { get; init; }

    [JsonIgnore]
    public Guid SubmissionId { get; init; }
}

internal sealed class DecideSubmissionValidator : AbstractValidator<DecideSubmissionCommand>
{
    private static readonly string[] Decisions =
        [SubmissionStatus.Approved, SubmissionStatus.CorrectionRequired, SubmissionStatus.Rejected];

    public DecideSubmissionValidator()
    {
        RuleFor(command => command.Decision).Must(value => Decisions.Contains(value, StringComparer.Ordinal))
            .WithErrorCode("decision_invalid").WithMessage("Choose approved, correction_required or rejected.");
        // Refused rather than ignored, so that nobody believes that the owner saw the note or that the date counts.
        When(command => command.Decision == SubmissionStatus.Approved, () =>
                RuleFor(command => command.Reason).Null()
                    .WithErrorCode("reason_invalid").WithMessage("An approval has no reason."))
            .Otherwise(() =>
            {
                RuleFor(command => command.Reason).OwnerReason();
                RuleFor(command => command.EndsOn).Null()
                    .WithErrorCode("ends_on_invalid").WithMessage("Only an approval has a last day.");
            });
    }
}

internal sealed class DecideSubmissionCommandHandler(
    SellerDbContext context, AgreementVersions agreements, IActivityGate activities, IActorContext actor,
    RecoverySettings recovery, TimeProvider time)
    : ICommandHandler<DecideSubmissionCommand, Result>
{
    public async Task<Result> Handle(DecideSubmissionCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, request.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        await context.LockBrandAsync(request.BrandId, cancellationToken);
        var submission = await context.Submissions.SingleOrDefaultAsync(
            row => row.BrandId == request.BrandId && row.Id == request.SubmissionId && row.Status != SubmissionStatus.Draft,
            cancellationToken);
        if (submission is null)
            return SubmissionError.Unknown();
        if (submission.Status != SubmissionStatus.Submitted)
            return SubmissionError.Decided();
        if (submission.Version != request.Version)
            return SubmissionError.Changed();

        if (request.Decision == SubmissionStatus.Approved)
        {
            var approved = await ApproveAsync(submission, request.EndsOn, cancellationToken);
            if (approved.IsFailure)
                return approved;
        }
        else
        {
            submission.Decline(request.Decision, request.Reason!, actor.AccountId!.Value, time.GetUtcNow());
        }

        context.AuditByOperator(
            AuditActions.VerificationDecided, submission.ToAuditTarget(), request.BrandId, actor, time,
            new AuditChanges("status").Add("status", SubmissionStatus.Submitted, submission.Status));
        context.AppendEvent(
            new VerificationDecided(submission.Id, submission.Version, submission.BrandId), recovery, time);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }

    private async Task<Result> ApproveAsync(Submission submission, DateOnly? endsOn, CancellationToken cancellationToken)
    {
        var accepted = await context.FindOwnerAcceptanceAsync(submission.BrandId, agreements.Current, cancellationToken);
        if (accepted is null)
            return SubmissionError.OwnerMustAcceptAgreement();

        var (operatorId, now) = (actor.AccountId!.Value, time.GetUtcNow());
        var documents = await context.LoadDocumentsAsync(submission, cancellationToken);
        var approved = submission.Approve(documents, endsOn, operatorId, now);
        if (!approved.TryGetValue(out var approval))
            return Result.Failure(approved.Errors);

        // Also one that has expired, because a brand has at most one without an end.
        var earlier = await context.Approvals.SingleOrDefaultAsync(
            row => row.BrandId == submission.BrandId && row.EndedAt == null, cancellationToken);
        if (earlier is not null)
        {
            earlier.Replace(operatorId, now);
            // Saved first, or the new row could reach the unique index before the earlier one leaves it.
            await context.SaveChangesAsync(cancellationToken);
        }

        context.Add(approval);
        return Result.Success();
    }
}

internal sealed class DecideSubmissionEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost($"{VerificationChanges.AdminPath}/submissions/{{submissionId:guid}}/decide",
                async (Guid id, Guid submissionId, DecideSubmissionCommand command, ISender sender,
                        CancellationToken cancellationToken) =>
                    (await sender.Send(command with { BrandId = id, SubmissionId = submissionId }, cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequirePermission(Permissions.VerificationDecide)
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status404NotFound, StatusCodes.Status409Conflict)
            .WithName("DecideSubmission")
            .WithTags("Admin");
}
