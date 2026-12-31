using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-009 and US-011: what a version needs before it can be submitted, and that its approval needs no more.</summary>
public sealed class SubmissionTests
{
    private static readonly DateTimeOffset Now = new(2027, 6, 30, 17, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ACompleteDraftIsFixedWithWhatItWasSubmittedWith()
    {
        var draft = Draft();
        var (acceptance, account) = (Guid.NewGuid(), Guid.NewGuid());

        Assert.True(draft.Submit([Document("identity", isStored: true)], acceptance, account, Now).IsSuccess);

        Assert.Equal((SubmissionStatus.Submitted, 2, acceptance, account, Now),
            (draft.Status, draft.ChecklistVersion, draft.AcceptanceId, draft.SubmittedBy, draft.SubmittedAt));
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
        Assert.Equal(["content_rights confirmation_required"], DocumentProblems(result.Errors));
    }

    [Fact]
    public void AnUnfinishedUploadIsNamed()
    {
        var result = Draft().Submit([Document("identity", isStored: true), Document("premises", isStored: false)],
            Guid.NewGuid(), Guid.NewGuid(), Now);

        Assert.Equal(["premises document_unfinished"], DocumentProblems(result.Errors));
    }

    [Fact]
    public void AVersionWithoutDocumentsIsApproved()
    {
        var submission = Draft();
        Assert.True(submission.Submit([], Guid.NewGuid(), Guid.NewGuid(), Now).IsSuccess);

        var approval = submission.Approve(Guid.NewGuid(), Now);

        Assert.Equal((SubmissionStatus.Approved, ApprovalStatus.Valid), (submission.Status, approval.Status));
    }

    private static Submission Draft()
    {
        var draft = Submission.Start(Guid.NewGuid(), null, Now);
        draft.Change(SubmissionSamples.Details);
        draft.ConfirmContentRights(true);
        return draft;
    }

    private static DraftDocument Document(string type, bool isStored) =>
        new(new SubmissionDocument { FileId = Guid.NewGuid(), Type = type }, isStored);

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
