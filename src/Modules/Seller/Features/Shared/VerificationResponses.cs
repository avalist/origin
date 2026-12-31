using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary><c>State</c> is <c>stored</c>, or <c>uploading</c> also for an upload that was cut off.</summary>
internal sealed record DocumentResponse(
    Guid FileId, string Type, string State, string ContentType, int Size, DateTimeOffset AddedAt)
{
    public static DocumentResponse Of(SubmissionDocument document, EvidenceFile file) => new(
        file.Id, document.Type, file.State, file.ContentType, file.Size, file.CreatedAt);
}
