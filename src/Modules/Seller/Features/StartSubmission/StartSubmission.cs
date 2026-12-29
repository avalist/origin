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

namespace Origin.Modules.Seller.Features.StartSubmission;

internal sealed record StartSubmissionCommand : ICommand<Result>;

internal sealed class StartSubmissionCommandHandler(
    SellerDbContext context, IActivityGate activities, IBrandContext caller, TimeProvider time)
    : ICommandHandler<StartSubmissionCommand, Result>
{
    public async Task<Result> Handle(StartSubmissionCommand request, CancellationToken cancellationToken)
    {
        var allowed = await activities.CheckAsync(Activity.BrandOnboarding, caller.BrandId, cancellationToken);
        if (allowed.IsFailure)
            return allowed;

        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);
        if (!await context.LockTeamAsync(caller, cancellationToken))
            return TeamError.NoLongerOwner();

        var latest = await context.Submissions.AsNoTracking().Where(row => row.BrandId == caller.BrandId)
            .OrderByDescending(row => row.Number).FirstOrDefaultAsync(cancellationToken);
        if (latest?.Status == SubmissionStatus.Submitted)
            return SubmissionError.Waiting();
        // Starting again, such as by a second click, keeps the draft.
        if (latest?.Status == SubmissionStatus.Draft)
            return Result.Success();

        var draft = Submission.Start(caller.BrandId, latest, time.GetUtcNow());
        context.Add(draft);
        if (latest is not null)
        {
            var documents = await context.SubmissionDocuments.AsNoTracking()
                .Where(row => row.BrandId == caller.BrandId && row.SubmissionId == latest.Id)
                .ToListAsync(cancellationToken);
            context.AddRange(documents.Select(document => document.CopyTo(draft)));
        }

        await context.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result.Success();
    }
}

internal sealed class StartSubmissionEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost(VerificationChanges.DraftPath,
                async (ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new StartSubmissionCommand(), cancellationToken))
                        .ToHttpResult(() => TypedResults.NoContent()))
            .RequireBrandOwner()
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status409Conflict)
            .WithName("StartSubmission")
            .WithTags("Brand");
}
