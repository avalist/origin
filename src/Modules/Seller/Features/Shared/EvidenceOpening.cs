using Origin.BuildingBlocks.Files;
using Origin.BuildingBlocks.Results;
using Origin.Modules.Seller.Domain;
using Origin.Modules.Seller.Infrastructure.Persistence;
using IHttpResult = Microsoft.AspNetCore.Http.IResult;

namespace Origin.Modules.Seller.Features.Shared;

internal sealed record OpenedFile(Guid Id, string ContentType, Stream Content)
{
    /// <summary>The original name is not kept, so the download gets a neutral one.</summary>
    public IHttpResult ToDownload() => PrivateFileHttp.Download(Content, ContentType, $"document-{Id}");
}

internal static class EvidenceOpening
{
    /// <summary>Saves the audit record that the caller added, and only then opens the file.</summary>
    public static async Task<Result<OpenedFile>> SaveAndOpenAsync(
        this SellerDbContext context, EvidenceFile file, IPrivateFileStore files, CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
        return (await files.OpenAsync(file.ObjectKey, cancellationToken))
            .Map(content => new OpenedFile(file.Id, file.ContentType, content));
    }
}
