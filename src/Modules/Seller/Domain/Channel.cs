namespace Origin.Modules.Seller.Domain;

internal static class ChannelTypes
{
    public static IReadOnlyList<string> All { get; } =
        ["website", "facebook", "instagram", "line", "tiktok", "shopee", "lazada", "other"];
}

internal static class ChannelCheckStatus
{
    /// <summary>The owner has a code and has not asked for the check yet.</summary>
    public const string Open = "open";

    /// <summary>An operator must look.</summary>
    public const string Waiting = "waiting";

    public const string Verified = "verified";
    public const string Refused = "refused";
    public const string Cancelled = "cancelled";

    public static IReadOnlyList<string> All { get; } = [Open, Waiting, Verified, Refused, Cancelled];
}

/// <summary>A page or shop of a brand outside this site.</summary>
internal sealed class Channel
{
    public const int AddressLength = 500;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>One of <see cref="ChannelTypes.All"/>.</summary>
    public required string Type { get; init; }

    public required string Address { get; init; }

    /// <summary>Rises with each change of the address, so that checks of an older one stop counting.</summary>
    public int AddressVersion { get; init; } = 1;

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RemovedAt { get; init; }
}

/// <summary>One check of one address version, with a code of its own.</summary>
internal sealed class ChannelCheck
{
    public const int CodeLength = 11;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid ChannelId { get; init; }
    public int AddressVersion { get; init; }

    /// <summary>Shown to the owner only.</summary>
    public required string Code { get; init; }

    public string Status { get; init; } = ChannelCheckStatus.Open;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? SubmittedAt { get; init; }

    /// <summary>The operator who verified or refused.</summary>
    public Guid? DecidedBy { get; init; }

    public DateTimeOffset? DecidedAt { get; init; }

    /// <summary>Where on the page the operator found the code.</summary>
    public string? FoundAt { get; init; }

    /// <summary>Why it was refused. Shown to the owner.</summary>
    public string? RefusalReason { get; init; }

    /// <summary>The end of a verification. Expiry is worked out from it and never stored.</summary>
    public DateTimeOffset? ValidUntil { get; init; }

    public DateTimeOffset? WithdrawnAt { get; init; }
    public Guid? WithdrawnBy { get; init; }

    /// <summary>Shown to the owner.</summary>
    public string? WithdrawalReason { get; init; }
}
