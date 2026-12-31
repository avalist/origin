using Origin.BuildingBlocks.Domain;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class SubmissionStatus
{
    public const string Draft = "draft";
    public const string Submitted = "submitted";
    public const string CorrectionRequired = "correction_required";
    public const string Rejected = "rejected";
    public const string Approved = "approved";

    public static IReadOnlyList<string> All { get; } = [Draft, Submitted, CorrectionRequired, Rejected, Approved];
}

internal static class SellerTypes
{
    public const string Person = "person";
    public const string Company = "company";

    public static IReadOnlyList<string> All { get; } = [Person, Company];
}

internal static class SellerRoles
{
    public static IReadOnlyList<string> All { get; } = ["maker", "importer", "reseller"];
}

internal static class DocumentTypes
{
    public const string Identity = "identity";
    public const string Premises = "premises";
    public const string FoodPermit = "food_permit";
    public const string ContentRights = "content_rights";

    public static IReadOnlyList<string> All { get; } = [Identity, Premises, FoodPermit, ContentRights];
}

internal static class VerificationLimits
{
    public const int Name = 200;
    public const int RegistrationNumber = 13;
    public const int AddressLine = 300;
    public const int Area = 100;
    public const int PostalCode = 5;
    public const int Email = 256;
    public const int Phone = 32;
    public const int Reason = 1000;
    public const int ShortestReason = 10;

    /// <summary>Per version.</summary>
    public const int Files = 20;
}

/// <summary>
/// What a brand says about itself. Any part of a draft can be missing. Bank details and national ID numbers have no
/// place here, so a request that sends them loses them.
/// </summary>
internal sealed record SubmissionDetails
{
    /// <summary>One of <see cref="SellerTypes.All"/>.</summary>
    public required string? SellerType { get; init; }

    public required string? LegalName { get; init; }

    /// <summary>For a company only.</summary>
    public required string? RegistrationNumber { get; init; }

    public required IReadOnlyList<string> Categories { get; init; }

    /// <summary>Some of <see cref="SellerRoles.All"/>.</summary>
    public required IReadOnlyList<string> Roles { get; init; }

    public required string? AddressLine { get; init; }
    public required string? Subdistrict { get; init; }
    public required string? District { get; init; }
    public required string? Province { get; init; }
    public required string? PostalCode { get; init; }

    /// <summary>Whether consumers may see more of the address than its district and province.</summary>
    public required bool FullAddressIsPublic { get; init; }

    /// <summary>For operators only, like the contact's email and phone.</summary>
    public required string? ContactName { get; init; }

    public required string? ContactEmail { get; init; }
    public required string? ContactPhone { get; init; }

    /// <summary>The name that consumers will see.</summary>
    public required string? PublicName { get; init; }

    public required string? PublicEmail { get; init; }
    public required string? PublicPhone { get; init; }
}

/// <summary>
/// One numbered version of what a brand says about itself. Parts of a draft can be empty. The details are fixed once
/// it is submitted.
/// </summary>
internal sealed class Submission
{
    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>Counts up from 1 within the brand.</summary>
    public int Number { get; init; }

    public string Status { get; private set; } = SubmissionStatus.Draft;

    // The columns of SubmissionDetails.
    public string? SellerType { get; private set; }
    public string? LegalName { get; private set; }
    public string? RegistrationNumber { get; private set; }
    public string[] Categories { get; private set; } = [];
    public string[] Roles { get; private set; } = [];
    public string? AddressLine { get; private set; }
    public string? Subdistrict { get; private set; }
    public string? District { get; private set; }
    public string? Province { get; private set; }
    public string? PostalCode { get; private set; }
    public bool FullAddressIsPublic { get; private set; }
    public string? ContactName { get; private set; }
    public string? ContactEmail { get; private set; }
    public string? ContactPhone { get; private set; }
    public string? PublicName { get; private set; }
    public string? PublicEmail { get; private set; }
    public string? PublicPhone { get; private set; }

    /// <summary>The brand may use its name, logo and photos.</summary>
    public bool ContentRightsConfirmed { get; private set; }

    /// <summary>The checklist this version was submitted with. Null for a draft.</summary>
    public int? ChecklistVersion { get; private set; }

    public Guid? AcceptanceId { get; private set; }
    public Guid? SubmittedBy { get; private set; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    /// <summary>The operator. The decision itself is the status.</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Shown to the owner. Empty for an approval.</summary>
    public string? DecisionReason { get; private set; }

    /// <summary>Raised when the details or the confirmation change, but not when files are added or removed.</summary>
    public int Version { get; private set; } = 1;

    /// <summary>Starts the version after <paramref name="latest"/> with the same details, or the first one.</summary>
    public static Submission Start(Guid brandId, Submission? latest, DateTimeOffset now)
    {
        var draft = new Submission
        {
            Id = Guid.CreateVersion7(now),
            BrandId = brandId,
            Number = (latest?.Number ?? 0) + 1,
            ContentRightsConfirmed = latest?.ContentRightsConfirmed ?? false
        };
        if (latest is not null)
            draft.Set(latest.Details());
        return draft;
    }

    public SubmissionDetails Details() => new()
    {
        SellerType = SellerType,
        LegalName = LegalName,
        RegistrationNumber = RegistrationNumber,
        Categories = Categories,
        Roles = Roles,
        AddressLine = AddressLine,
        Subdistrict = Subdistrict,
        District = District,
        Province = Province,
        PostalCode = PostalCode,
        FullAddressIsPublic = FullAddressIsPublic,
        ContactName = ContactName,
        ContactEmail = ContactEmail,
        ContactPhone = ContactPhone,
        PublicName = PublicName,
        PublicEmail = PublicEmail,
        PublicPhone = PublicPhone
    };

    public void Change(SubmissionDetails details)
    {
        ThrowIfFixed();
        Set(details);
        Version++;
    }

    public void ConfirmContentRights(bool confirmed)
    {
        ThrowIfFixed();
        ContentRightsConfirmed = confirmed;
        Version++;
    }

    /// <summary>Fixes this version and lets it wait for review, or names every part that stops it.</summary>
    public Result Submit(
        IReadOnlyCollection<DraftDocument> documents, Guid acceptanceId, Guid accountId, DateTimeOffset now)
    {
        ThrowIfFixed();
        List<Error> problems = [.. MissingDetails(), .. VerificationChecklist.Problems(this, documents)];
        if (problems.Count > 0)
            return Result.Failure(problems.Prepend(SubmissionError.Incomplete()));

        Status = SubmissionStatus.Submitted;
        ChecklistVersion = VerificationChecklist.Version;
        AcceptanceId = acceptanceId;
        SubmittedBy = accountId;
        SubmittedAt = now;
        Version++;
        return Result.Success();
    }

    /// <summary>Approves this version, with or without documents. End the earlier approval too.</summary>
    public Approval Approve(Guid operatorId, DateTimeOffset now)
    {
        ThrowIfNotWaiting();
        Decide(SubmissionStatus.Approved, null, operatorId, now);
        return Approval.Of(this, operatorId, now);
    }

    /// <summary>
    /// Asks for corrections or rejects this version. <paramref name="status"/> is one of
    /// <see cref="SubmissionStatus.CorrectionRequired"/> and <see cref="SubmissionStatus.Rejected"/>.
    /// </summary>
    public void Decline(string status, string reason, Guid operatorId, DateTimeOffset now)
    {
        ThrowIfNotWaiting();
        Decide(status, reason.Trim(), operatorId, now);
    }

    private void Decide(string status, string? reason, Guid operatorId, DateTimeOffset now)
    {
        Status = status;
        DecisionReason = reason;
        DecidedBy = operatorId;
        DecidedAt = now;
        Version++;
    }

    private IEnumerable<Error> MissingDetails()
    {
        (string Field, bool IsMissing)[] required =
        [
            ("sellerType", SellerType is null),
            ("legalName", LegalName is null),
            ("registrationNumber", SellerType == SellerTypes.Company && RegistrationNumber is null),
            ("categories", Categories.Length == 0),
            ("roles", Roles.Length == 0),
            ("addressLine", AddressLine is null),
            ("subdistrict", Subdistrict is null),
            ("district", District is null),
            ("province", Province is null),
            ("postalCode", PostalCode is null),
            ("contactName", ContactName is null),
            ("contactEmail", ContactEmail is null),
            ("contactPhone", ContactPhone is null),
            ("publicName", PublicName is null)
        ];
        return required.Where(part => part.IsMissing)
            .Select(part => Error.Validation("required", "Fill in this part.", $"details.{part.Field}"));
    }

    private void Set(SubmissionDetails details)
    {
        SellerType = Clean(details.SellerType);
        LegalName = Clean(details.LegalName);
        RegistrationNumber = Clean(details.RegistrationNumber);
        Categories = [.. BrandCategories.All.Intersect(details.Categories, StringComparer.Ordinal)];
        Roles = [.. SellerRoles.All.Intersect(details.Roles, StringComparer.Ordinal)];
        AddressLine = Clean(details.AddressLine);
        Subdistrict = Clean(details.Subdistrict);
        District = Clean(details.District);
        Province = Clean(details.Province);
        PostalCode = Clean(details.PostalCode);
        FullAddressIsPublic = details.FullAddressIsPublic;
        ContactName = Clean(details.ContactName);
        ContactEmail = Clean(details.ContactEmail);
        ContactPhone = Clean(details.ContactPhone);
        PublicName = Clean(details.PublicName);
        PublicEmail = Clean(details.PublicEmail);
        PublicPhone = Clean(details.PublicPhone);
    }

    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Callers look only for drafts, so this is a mistake in the code.</summary>
    private void ThrowIfFixed()
    {
        if (Status != SubmissionStatus.Draft)
            throw new InvalidOperationException("The version was submitted and cannot change.");
    }

    private void ThrowIfNotWaiting()
    {
        if (Status != SubmissionStatus.Submitted)
            throw new InvalidOperationException("The version does not wait for a decision.");
    }
}

/// <summary>A file used as one of the documents of a version. A copied version can use the same file.</summary>
internal sealed class SubmissionDocument
{
    public Guid BrandId { get; init; }
    public Guid SubmissionId { get; init; }
    public Guid FileId { get; init; }

    /// <summary>One of <see cref="DocumentTypes.All"/>.</summary>
    public required string Type { get; init; }

    /// <summary>The same document in a later version.</summary>
    public SubmissionDocument CopyTo(Submission draft) => new()
    {
        BrandId = BrandId,
        SubmissionId = draft.Id,
        FileId = FileId,
        Type = Type
    };
}

/// <summary>A document with the state of its file.</summary>
internal sealed record DraftDocument(SubmissionDocument Document, bool IsStored);
