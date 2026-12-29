using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-009: what a version needs before it can be submitted.</summary>
public sealed class SubmissionTests
{
    /// <summary>Already 1 July in Thailand.</summary>
    private static readonly DateTimeOffset Now = new(2027, 6, 30, 17, 0, 0, TimeSpan.Zero);

    private static readonly DateOnly Today = new(2027, 7, 1);

    [Fact]
    public void ACompleteDraftIsFixedWithWhatItWasSubmittedWith()
    {
        var draft = Draft();
        var (acceptance, account) = (Guid.NewGuid(), Guid.NewGuid());

        Assert.True(draft.Submit([Document("identity", Today), Document("premises")], acceptance, account, Now).IsSuccess);

        Assert.Equal((SubmissionStatus.Submitted, acceptance, account, Now),
            (draft.Status, draft.AcceptanceId, draft.SubmittedBy, draft.SubmittedAt));
        Assert.Throws<InvalidOperationException>(() => draft.Change(SubmissionSamples.Details));
    }

    [Fact]
    public void AnEmptyDraftNamesEveryPartToFillIn()
    {
        var result = Submission.Start(Guid.NewGuid(), null, Now).Submit([], Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.Equal("submission_incomplete", result.Errors[0].Code);
        // A registration number is needed only from a company.
        Assert.Equal(
        [
            "sellerType", "legalName", "categories", "roles", "addressLine", "subdistrict", "district", "province",
            "postalCode", "contactName", "contactEmail", "contactPhone", "publicName"
        ], result.Errors.Where(error => error.Code == "required").Select(error => error.Field!["details.".Length..]));
        Assert.Equal(["identity document_missing", "premises document_missing", "food_permit document_missing",
            "content_rights confirmation_required"], DocumentProblems(result.Errors));
    }

    [Theory]
    [InlineData("identity", -1, true, "identity document_expired")]
    [InlineData("identity", null, true, "identity expiry_missing")]
    [InlineData("premises", 1, false, "premises document_unfinished")]
    [InlineData("food_permit", -1, true, "food_permit document_expired")]
    [InlineData("content_rights", -1, true, null)]
    public void EveryFileOfTheVersionCounts(string type, int? daysLeft, bool isStored, string? problem)
    {
        var extra = Document(type, daysLeft is { } days ? Today.AddDays(days) : null, neverExpires: false, isStored);

        var result = Draft().Submit([Document("identity"), Document("premises"), extra], Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.Equal(problem is null ? [] : [problem], DocumentProblems(result.Errors));
    }

    [Fact]
    public void AFoodPermitReplacesTheReason()
    {
        var draft = Draft();
        draft.Answer(null, contentRightsConfirmed: true);

        Assert.True(draft.Submit([Document("identity"), Document("premises"), Document("food_permit")],
            Guid.NewGuid(), Guid.NewGuid(), Now).IsSuccess);
    }

    private static Submission Draft()
    {
        var draft = Submission.Start(Guid.NewGuid(), null, Now);
        draft.Change(SubmissionSamples.Details);
        draft.Answer("Sells whole beans only", contentRightsConfirmed: true);
        return draft;
    }

    private static DraftDocument Document(string type, DateOnly? expiresOn = null) =>
        Document(type, expiresOn, neverExpires: expiresOn is null, isStored: true);

    private static DraftDocument Document(string type, DateOnly? expiresOn, bool neverExpires, bool isStored)
    {
        var document = new SubmissionDocument { FileId = Guid.NewGuid(), Type = type };
        document.SetExpiry(expiresOn, neverExpires);
        return new(document, isStored);
    }

    private static IEnumerable<string> DocumentProblems(IEnumerable<BuildingBlocks.Results.Error> errors) =>
        errors.Where(error => error.Field?.StartsWith("documents.", StringComparison.Ordinal) == true)
            .Select(error => $"{error.Field!["documents.".Length..]} {error.Code}");
}

internal static class SubmissionSamples
{
    public static SubmissionDetails Details { get; } = new()
    {
        SellerType = "company", LegalName = "Synthetic Co., Ltd.", RegistrationNumber = "0100000000001",
        Categories = ["coffee"], Roles = ["maker"], AddressLine = "1 Synthetic Road", Subdistrict = "Subdistrict",
        District = "District", Province = "Province", PostalCode = "10000", FullAddressIsPublic = false,
        ContactName = "Contact", ContactEmail = "contact@example.test", ContactPhone = "+66 2 000 0000",
        PublicName = "Synthetic", PublicEmail = null, PublicPhone = null
    };
}
