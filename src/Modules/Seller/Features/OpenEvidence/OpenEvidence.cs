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

namespace Origin.Modules.Seller.Features.OpenEvidence;

/// <summary>A command, because every opening is recorded.</summary>
internal sealed record OpenEvidenceCommand(Guid FileId) : ICommand<Result<OpenedFile>>;

internal sealed record OpenedFile(Guid Id, string ContentType, Stream Content);

internal sealed class OpenEvidenceCommandHandler(
    SellerDbContext context, IPrivateFileStore files, IBrandContext caller, IActorContext actor, TimeProvider time)
    : ICommandHandler<OpenEvidenceCommand, Result<OpenedFile>>
{
    public async Task<Result<OpenedFile>> Handle(OpenEvidenceCommand request, CancellationToken cancellationToken)
    {
        var file = await context.EvidenceFiles.AsNoTracking().SingleOrDefaultAsync(
            row => row.BrandId == caller.BrandId && row.Id == request.FileId && row.State == EvidenceFileState.Stored,
            cancellationToken);
        if (file is null)
            return EvidenceError.Unknown();

        // Saved first, so that no file is sent without a record.
        context.AuditByOwner(AuditActions.EvidenceOpened, file.ToAuditTarget(), caller, actor, time);
        await context.SaveChangesAsync(cancellationToken);
        return (await files.OpenAsync(file.ObjectKey, cancellationToken))
            .Map(content => new OpenedFile(file.Id, file.ContentType, content));
    }
}

internal sealed class OpenEvidenceEndpoint : IEndpoint
{
    public static void MapEndpoint(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet($"{VerificationChanges.Path}/files/{{id:guid}}",
                async (Guid id, ISender sender, CancellationToken cancellationToken) =>
                    (await sender.Send(new OpenEvidenceCommand(id), cancellationToken))
                        .ToHttpResult(file => PrivateFileHttp.Download(file.Content, file.ContentType, $"document-{file.Id}")))
            .RequireBrandOwner()
            .Produces<Stream>(StatusCodes.Status200OK, "application/pdf", "image/jpeg", "image/png")
            .ProducesProblems(
                StatusCodes.Status401Unauthorized, StatusCodes.Status403Forbidden, StatusCodes.Status404NotFound,
                StatusCodes.Status503ServiceUnavailable)
            .WithName("OpenEvidence")
            .WithTags("Brand");
}
