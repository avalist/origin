using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-009 and US-011: what a version needs before it can be submitted, and how long its approval lasts.</summary>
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

    [Theory]
    [InlineData(null, null, 365)] // 2028 has 29 February, so 12 months are 366 days, counted from day 0.
    [InlineData(null, 30, 30)]
    [InlineData(100, null, 100)]
    [InlineData(100, 100, 100)]
    [InlineData(0, null, 0)]
    public void AnApprovalEndsAfterTwelveMonthsOrWithADocumentOrOnAnEarlierDay(int? documentDays, int? chosenDays, int lastDay)
    {
        var (submission, documents) = Waiting(documentDays);

        Assert.True(submission.Approve(documents, Day(chosenDays), Guid.NewGuid(), Now).TryGetValue(out var approval));

        // Now is the first moment of a day in Thailand, so 12 months end with a whole day too.
        Assert.Equal(Now.AddDays(lastDay + 1), approval.ValidUntil);
        Assert.Equal(SubmissionStatus.Approved, submission.Status);
    }

    [Theory]
    [InlineData(null, 366)]
    [InlineData(100, 101)]
    [InlineData(null, -1)]
    public void AnApprovalCannotEndLaterThanItMayOrInThePast(int? documentDays, int chosenDays)
    {
        var (submission, documents) = Waiting(documentDays);

        var result = submission.Approve(documents, Day(chosenDays), Guid.NewGuid(), Now);

        Assert.Equal("ends_on_invalid", Assert.Single(result.Errors).Code);
        Assert.Equal(SubmissionStatus.Submitted, submission.Status);
    }

    [Fact]
    public void AnExpiredConfirmationFileDoesNotShortenAnApproval()
    {
        var (submission, documents) = Waiting(null);

        Assert.True(submission.Approve([.. documents, Document("content_rights", Today.AddDays(-1))], null, Guid.NewGuid(), Now)
            .TryGetValue(out var approval));

        Assert.Equal(Now.AddMonths(12), approval.ValidUntil);
    }

    /// <summary>9999-12-31 is a common way to write "never", and has no day after it.</summary>
    [Fact]
    public void TheLastPossibleDateNeitherShortensAnApprovalNorCanBeChosen()
    {
        var submission = Draft();
        DraftDocument[] documents = [Document("identity", DateOnly.MaxValue), Document("premises", DateOnly.MaxValue)];
        Assert.True(submission.Submit(documents, Guid.NewGuid(), Guid.NewGuid(), Now).IsSuccess);

        Assert.Equal(Today.AddYears(1).AddDays(-1), submission.LatestEndsOn(documents, Now));
        Assert.Equal("ends_on_invalid",
            Assert.Single(submission.Approve(documents, DateOnly.MaxValue, Guid.NewGuid(), Now).Errors).Code);
        Assert.True(submission.Approve(documents, null, Guid.NewGuid(), Now).TryGetValue(out var approval));
        Assert.Equal(Now.AddMonths(12), approval.ValidUntil);
    }

    private static DateOnly? Day(int? days) => days is { } count ? Today.AddDays(count) : null;

    private static (Submission Submission, IReadOnlyList<DraftDocument> Documents) Waiting(int? documentDays)
    {
        var submission = Draft();
        DraftDocument[] documents = [Document("identity"), Document("premises", Day(documentDays))];
        Assert.True(submission.Submit(documents, Guid.NewGuid(), Guid.NewGuid(), Now).IsSuccess);
        return (submission, documents);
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
