using Origin.BuildingBlocks.Domain;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class DocumentRules
{
    public const string Required = "required";

    /// <summary>A document, or a reason why none applies.</summary>
    public const string RequiredOrReason = "required_or_reason";

    /// <summary>The owner must confirm. The file is optional.</summary>
    public const string Confirmation = "confirmation";
}

/// <summary><c>Type</c> is one of <see cref="DocumentTypes.All"/> and <c>Rule</c> one of <see cref="DocumentRules"/>.</summary>
internal sealed record ChecklistItem(string Type, string Rule);

/// <summary>
/// The documents that a submission needs. A released version is never edited, because submissions keep the number of
/// the one they were made with.
/// </summary>
internal sealed record VerificationChecklist(int Version, IReadOnlyList<ChecklistItem> Items)
{
    /// <summary>Oldest first. Version 1 is provisional.</summary>
    private static readonly VerificationChecklist[] Released =
    [
        new(1,
        [
            new(DocumentTypes.Identity, DocumentRules.Required),
            new(DocumentTypes.Premises, DocumentRules.Required),
            new(DocumentTypes.FoodPermit, DocumentRules.RequiredOrReason),
            new(DocumentTypes.ContentRights, DocumentRules.Confirmation)
        ])
    ];

    public static VerificationChecklist Current => Released[^1];

    public static VerificationChecklist Of(int version) => Released.Single(checklist => checklist.Version == version);

    /// <summary>One or more errors for each document to fix, in the order of the checklist.</summary>
    public IEnumerable<Error> Problems(
        Submission submission, IReadOnlyCollection<DraftDocument> documents, DateTimeOffset now)
    {
        var today = ThaiDay.Of(now);
        return Items.SelectMany(item => Problems(
            item, submission, [.. documents.Where(row => row.Document.Type == item.Type)], today));
    }

    /// <summary>The last valid day of the first document to expire, or null if none does.</summary>
    public DateOnly? FirstExpiry(IEnumerable<DraftDocument> documents)
    {
        // The file behind a confirmation is optional, so it can expire without any effect.
        var types = Items.Where(item => item.Rule != DocumentRules.Confirmation).Select(item => item.Type).ToList();
        return documents.Where(row => types.Contains(row.Document.Type)).Min(row => row.Document.ExpiresOn);
    }

    private static IEnumerable<Error> Problems(
        ChecklistItem item, Submission submission, IReadOnlyList<DraftDocument> files, DateOnly today)
    {
        if (item.Rule == DocumentRules.Confirmation && !submission.ContentRightsConfirmed)
            yield return Problem(item, "confirmation_required", "Confirm that the brand may use this content.");

        var fileIsRequired = item.Rule == DocumentRules.Required
            || (item.Rule == DocumentRules.RequiredOrReason && submission.NoFoodPermitReason is null);
        if (fileIsRequired && files.Count == 0)
            yield return Problem(item, "document_missing", "Add this document.");

        // An upload that finished later would change a version that is already fixed.
        if (files.Any(file => !file.IsStored))
            yield return Problem(item, "document_unfinished", "Wait for the upload, or remove the file.");
        if (files.Any(file => file.Document is { ExpiresOn: null, NeverExpires: false }))
            yield return Problem(item, "expiry_missing", "Give the expiry date, or say that there is none.");
        if (item.Rule != DocumentRules.Confirmation && files.Any(file => file.Document.ExpiresOn < today))
            yield return Problem(item, "document_expired", "Replace the expired document.");
    }

    private static Error Problem(ChecklistItem item, string code, string message) =>
        Error.Validation(code, message, $"documents.{item.Type}");
}
