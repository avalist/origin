using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Http;
using Origin.BuildingBlocks.Messaging;
using Origin.BuildingBlocks.Modules;
using Origin.BuildingBlocks.Results;
using Origin.BuildingBlocks.Security;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Features.Shared;
using Origin.Modules.Seller.Infrastructure.Persistence;

namespace Origin.Modules.Seller.Features.OpenBrandEvidence;

/// <summary>An operator opens a document. A command, because every opening is recorded.</summary>
internal sealed record OpenBrandEvidenceCommand(Guid BrandId, Guid FileId) : ICommand<Result<OpenedFile>>;

internal sealed class OpenBrandEvidenceCommandHandler(
    SellerDbContext context, IPrivateFileStore files, IActorContext actor, TimeProvider time)
    : ICommandHandler<OpenBrandEvidenceCommand, Result<OpenedFile>>
{
    public async Task<Result<OpenedFile>> Handle(OpenBrandEvidenceCommand request, CancellationToken cancellationToken)
    {
        // Until the owner submits a file, it is theirs alone.
        var file = await context.EvidenceFiles.AsNoTracking().SingleOrDefaultAsync(
            row => row.BrandId == request.BrandId && row.Id == request.FileId && row.State == EvidenceFileState.Stored
                && context.SubmissionDocuments.Any(document => document.BrandId == row.BrandId && document.FileId == row.Id
                    && context.Submissions.Any(submission => submission.BrandId == document.BrandId
                        && submission.Id == document.SubmissionId && submission.Status != SubmissionStatus.Draft)),
            cancellationToken);
        if (file is null)
            return EvidenceError.Unknown();

        context.AuditByOperator(AuditActions.EvidenceOpened, file.ToAuditTarget(), request.BrandId, actor, time);
        return await context.SaveAndOpenAsync(file, files, cancellationToken);
    }
}

internal sealed class OpenBrandEvidenceEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{VerificationChanges.AdminPath}/files/{{fileId:guid}}",
                async (Guid id, Guid fileId, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new OpenBrandEvidenceCommand(id, fileId), cancellationToken))
                        .ToHttpResult(file => file.ToDownload()))
            .RequirePermission(Permissions.EvidenceRead)
            .Produces<Stream>(StatusCodes.Status200OK, "application/pdf", "image/jpeg", "image/png")
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
                StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenBrandEvidence")
            .WithTags("Admin");
}
