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
using Origin.BuildingBlocks.Stages;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.SaveSubmissionDocuments;

/// <summary><c>ExpiresOn</c> is the last valid day. With neither a date nor <c>NeverExpires</c>, the answer stays open.</summary>
internal sealed record DocumentExpiry(Guid FileId, DateOnly? ExpiresOn, bool NeverExpires);

/// <summary><c>Version</c> is the one the owner saw. Files that are not listed keep their dates.</summary>
internal sealed record SaveSubmissionDocumentsCommand(
    int Version, IReadOnlyList<DocumentExpiry> Documents, string? NoFoodPermitReason, bool ContentRightsConfirmed)
    : ICommand<Result>;

internal sealed class SaveSubmissionDocumentsValidator : AbstractValidator<SaveSubmissionDocumentsCommand>
{
    public SaveSubmissionDocumentsValidator()
    {
        RuleFor(command => command.Documents)
            .Must(rows => rows is not null && rows.All(row => row is not null && !(row.NeverExpires && row.ExpiresOn is not null))
                && rows.DistinctBy(row => row.FileId).Count() == rows.Count)
            .WithErrorCode("documents_invalid").WithMessage("Give each file once, with a date or as never expiring.");
        RuleFor(command => command.NoFoodPermitReason)
            .Must(value => string.IsNullOrWhiteSpace(value)
                || (value.Trim().Length is >= VerificationLimits.ShortestReason and <= VerificationLimits.Reason
                    && !value.Any(character => char.IsControl(character) && character is not ('\r' or '\n'))))
            .WithErrorCode("reason_invalid").WithMessage("Give a reason of 10 to 1,000 characters.");
    }
}

internal sealed class SaveSubmissionDocumentsCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller)
    : ICommandHandler<SaveSubmissionDocumentsCommand, Result>
{
    public async Task<Result> Handle(SaveSubmissionDocumentsCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        var found = await context.LockDraftAsync(caller, cancellationToken);
        if (!found.TryGetValue(out var draft))
            return found.Errors[0];
        if (draft.Version != request.Version)
            return SubmissionError.Changed();

        var documents = await context.SubmissionDocuments
            .Where(row => row.BrandId == caller.BrandId && row.SubmissionId == draft.Id)
            .ToDictionaryAsync(row => row.FileId, cancellationToken);
        foreach (var answer in request.Documents)
        {
            // Removed in the meantime, or never part of this draft.
            if (!documents.TryGetValue(answer.FileId, out var document))
                return SubmissionError.Changed();
            document.SetExpiry(answer.ExpiresOn, answer.NeverExpires);
        }

        draft.Answer(request.NoFoodPermitReason, request.ContentRightsConfirmed);
        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class SaveSubmissionDocumentsEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPut($"{VerificationChanges.DraftPath}/documents",
                async (SaveSubmissionDocumentsCommand command, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(command, cancellationToken)).ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status400BadRequest, StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden,
                StatusCodes.Status409Conflict)
            .WithName("SaveSubmissionDocuments")
            .WithTags("Brand");
}
