using System.Linq.Expressions;
using System.Security.Cryptography;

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

/// <summary>
/// A page or shop of a brand outside this site. It counts as verified while it is not removed and a check of its
/// current address version counts.
/// </summary>
internal sealed class Channel
{
    public const int AddressLength = 500;

    /// <summary>The most that a brand can have at a time.</summary>
    public const int Limit = 10;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }

    /// <summary>One of <see cref="ChannelTypes.All"/>.</summary>
    public required string Type { get; init; }

    /// <summary>As <see cref="ChannelAddress.Normalize"/> returned it.</summary>
    public string Address { get; private set; } = "";

    /// <summary>Rises with each change of the address, so that checks of an older one stop counting.</summary>
    public int AddressVersion { get; private set; } = 1;

    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? RemovedAt { get; private set; }

    public static Channel Add(Guid brandId, string type, string address, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = brandId,
        Type = type,
        Address = address,
        CreatedAt = now
    };

    /// <summary>Ends any verification, because the checks were of another address. Cancel an unfinished one too.</summary>
    public void ChangeAddress(string address)
    {
        Address = address;
        AddressVersion++;
    }

    public void Remove(DateTimeOffset now) => RemovedAt = now;
}

/// <summary>One check of one address version, with a code of its own.</summary>
internal sealed class ChannelCheck
{
    public const int CodeLength = 11;

    /// <summary>How long a verification lasts.</summary>
    public const int Months = 12;

    private const string CodeStart = "CC-";

    /// <summary>Leaves out characters that look alike, such as 0 and O, 1 and I, 5 and S, or 8 and B.</summary>
    private const string CodeCharacters = "ACDEFGHJKMNPQRTVWXY34679";

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public Guid ChannelId { get; init; }
    public int AddressVersion { get; init; }

    /// <summary>Shown to the owner only.</summary>
    public required string Code { get; init; }

    public string Status { get; private set; } = ChannelCheckStatus.Open;
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset? SubmittedAt { get; private set; }

    /// <summary>The operator who verified or refused.</summary>
    public Guid? DecidedBy { get; private set; }

    public DateTimeOffset? DecidedAt { get; private set; }

    /// <summary>Where on the page the operator found the code.</summary>
    public string? FoundAt { get; private set; }

    /// <summary>Why it was refused. Shown to the owner.</summary>
    public string? RefusalReason { get; private set; }

    /// <summary>The end of a verification. Expiry is worked out from it and never stored.</summary>
    public DateTimeOffset? ValidUntil { get; private set; }

    public DateTimeOffset? WithdrawnAt { get; private set; }
    public Guid? WithdrawnBy { get; private set; }

    /// <summary>Shown to the owner.</summary>
    public string? WithdrawalReason { get; private set; }

    public bool IsInProgress => Status is ChannelCheckStatus.Open or ChannelCheckStatus.Waiting;

    /// <summary>
    /// The verifications that count, as far as the check itself shows it. The channel must also still be there with
    /// the same address version. A channel can have several, because a new check does not end the earlier one.
    /// </summary>
    public static Expression<Func<ChannelCheck, bool>> CountsAt(DateTimeOffset now) =>
        row => row.Status == ChannelCheckStatus.Verified && row.WithdrawnAt == null && row.ValidUntil > now;

    public static ChannelCheck Start(Channel channel, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = channel.BrandId,
        ChannelId = channel.Id,
        AddressVersion = channel.AddressVersion,
        Code = CodeStart + RandomNumberGenerator.GetString(CodeCharacters, CodeLength - CodeStart.Length),
        CreatedAt = now
    };

    /// <summary>Whether this is the code. Small letters and spaces around it do not matter.</summary>
    public bool HasCode(string code) => string.Equals(code.Trim(), Code, StringComparison.OrdinalIgnoreCase);

    public void Submit(DateTimeOffset now)
    {
        Require(ChannelCheckStatus.Open);
        Status = ChannelCheckStatus.Waiting;
        SubmittedAt = now;
    }

    public void Verify(string foundAt, Guid operatorId, DateTimeOffset now)
    {
        Decide(ChannelCheckStatus.Verified, operatorId, now);
        FoundAt = foundAt.Trim();
        ValidUntil = now.AddMonths(Months);
    }

    public void Refuse(string reason, Guid operatorId, DateTimeOffset now)
    {
        Decide(ChannelCheckStatus.Refused, operatorId, now);
        RefusalReason = reason.Trim();
    }

    /// <summary>For a check in progress whose address was changed or removed.</summary>
    public void Cancel()
    {
        if (!IsInProgress)
            throw new InvalidOperationException("The check is not in progress.");

        Status = ChannelCheckStatus.Cancelled;
    }

    public void Withdraw(string reason, Guid operatorId, DateTimeOffset now)
    {
        Require(ChannelCheckStatus.Verified);
        WithdrawnAt = now;
        WithdrawnBy = operatorId;
        WithdrawalReason = reason.Trim();
    }

    private void Decide(string status, Guid operatorId, DateTimeOffset now)
    {
        Require(ChannelCheckStatus.Waiting);
        Status = status;
        DecidedBy = operatorId;
        DecidedAt = now;
    }

    private void Require(string status)
    {
        if (Status != status)
            throw new InvalidOperationException($"The check is not {status}.");
    }
}
