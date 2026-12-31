using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class DocumentRules
{
    /// <summary>The owner may add files. An operator who needs one asks for it with a correction.</summary>
    public const string Optional = "optional";

    /// <summary>The owner must confirm. The file is optional.</summary>
    public const string Confirmation = "confirmation";
}

/// <summary><c>Type</c> is one of <see cref="DocumentTypes.All"/> and <c>Rule</c> one of <see cref="DocumentRules"/>.</summary>
internal sealed record ChecklistItem(string Type, string Rule);

/// <summary>
/// The document types and rules that apply now. A submission records <see cref="Version"/> when it is submitted, so
/// raise it when the rules change. An open draft follows the current rules.
/// </summary>
internal static class VerificationChecklist
{
    /// <summary>Provisional, like version 1, which required documents and their expiry dates.</summary>
    public const int Version = 2;

    public static IReadOnlyList<ChecklistItem> Items { get; } =
    [
        new(DocumentTypes.Identity, DocumentRules.Optional),
        new(DocumentTypes.Premises, DocumentRules.Optional),
        new(DocumentTypes.FoodPermit, DocumentRules.Optional),
        new(DocumentTypes.ContentRights, DocumentRules.Confirmation)
    ];

    /// <summary>One or more errors for each document to fix, in the order of the checklist.</summary>
    public static IEnumerable<Error> Problems(Submission submission, IReadOnlyCollection<DraftDocument> documents)
    {
        foreach (var item in Items)
        {
            if (item.Rule == DocumentRules.Confirmation && !submission.ContentRightsConfirmed)
                yield return Problem(item, "confirmation_required", "Confirm that the brand may use this content.");

            // An upload that finished later would change a version that is already fixed.
            if (documents.Any(row => row.Document.Type == item.Type && !row.IsStored))
                yield return Problem(item, "document_unfinished", "Wait for the upload, or remove the file.");
        }
    }

    private static Error Problem(ChecklistItem item, string code, string message) =>
        Error.Validation(code, message, $"documents.{item.Type}");
}
