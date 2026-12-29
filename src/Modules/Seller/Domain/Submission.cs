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

    public string Status { get; init; } = SubmissionStatus.Draft;

    /// <summary>One of <see cref="SellerTypes.All"/>.</summary>
    public string? SellerType { get; init; }

    public string? LegalName { get; init; }

    /// <summary>For a company only. A national ID number is never asked for.</summary>
    public string? RegistrationNumber { get; init; }

    public string[] Categories { get; init; } = [];
    public string[] Roles { get; init; } = [];

    public string? AddressLine { get; init; }
    public string? Subdistrict { get; init; }
    public string? District { get; init; }
    public string? Province { get; init; }
    public string? PostalCode { get; init; }

    /// <summary>Whether consumers may see more of the address than its district and province.</summary>
    public bool FullAddressIsPublic { get; init; }

    /// <summary>For operators only, like the contact's email and phone.</summary>
    public string? ContactName { get; init; }

    public string? ContactEmail { get; init; }
    public string? ContactPhone { get; init; }

    public string? PublicName { get; init; }
    public string? PublicEmail { get; init; }
    public string? PublicPhone { get; init; }

    /// <summary>Why no food permit applies, if there is no such document.</summary>
    public string? NoFoodPermitReason { get; init; }

    /// <summary>The brand may use its name, logo and photos.</summary>
    public bool ContentRightsConfirmed { get; init; }

    /// <summary>The checklist this version was made with.</summary>
    public int ChecklistVersion { get; init; }

    public Guid? AcceptanceId { get; init; }
    public Guid? SubmittedBy { get; init; }
    public DateTimeOffset? SubmittedAt { get; init; }

    /// <summary>The operator. The decision itself is the status.</summary>
    public Guid? DecidedBy { get; init; }

    public DateTimeOffset? DecidedAt { get; init; }

    /// <summary>Shown to the owner.</summary>
    public string? DecisionReason { get; init; }

    public int Version { get; init; } = 1;
}

/// <summary>A file used as one of the documents of a version. A copied version can use the same file.</summary>
internal sealed class SubmissionDocument
{
    public Guid BrandId { get; init; }
    public Guid SubmissionId { get; init; }
    public Guid FileId { get; init; }

    /// <summary>One of <see cref="DocumentTypes.All"/>.</summary>
    public required string Type { get; init; }

    /// <summary>The last valid day, in Thailand.</summary>
    public DateOnly? ExpiresOn { get; init; }

    /// <summary>The owner said that it does not expire. Without this and a date, the owner has not answered yet.</summary>
    public bool NeverExpires { get; init; }
}
