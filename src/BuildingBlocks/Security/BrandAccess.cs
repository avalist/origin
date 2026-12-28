using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;

namespace Origin.BuildingBlocks.Security;

/// <summary>What an owner can let staff do in their brand. The owner holds all of them.</summary>
public static class BrandRights
{
    public const string ProductsManage = "products.manage";
    public const string StorefrontManage = "storefront.manage";
    public const string ComplaintsReply = "complaints.reply";
    public const string ReportsRead = "reports.read";
    public const string EvidenceAccess = "evidence.access";

    public static IReadOnlyList<string> All { get; } =
        [ProductsManage, StorefrontManage, ComplaintsReply, ReportsRead, EvidenceAccess];

    /// <summary>A sensitive right also needs an account with a verified authenticator.</summary>
    public static bool IsSensitive(string right) => right == EvidenceAccess;
}

public enum BrandRole
{
    Owner,
    Staff
}

/// <summary>
/// The claims of a brand session that has finished signing in. The Identity module issues them and only for requests
/// in the brand area.
/// </summary>
public static class BrandClaims
{
    /// <summary>The ID of the signed-in account.</summary>
    public const string Account = "origin:brand_account";

    /// <summary>Present when the account of the session has a verified authenticator.</summary>
    public const string Authenticator = "origin:brand_authenticator";
}

/// <summary>
/// What a brand endpoint needs of the caller's active membership. The Seller module decides it, and without that
/// module every such endpoint is denied. It is added to the rule that the session is active.
/// </summary>
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
public sealed class BrandAccessAttribute : AuthorizeAttribute, IAuthorizationRequirement, IAuthorizationRequirementData
{
    internal BrandAccessAttribute(bool ownerOnly, string? right)
    {
        OwnerOnly = ownerOnly;
        Right = right;
    }

    public bool OwnerOnly { get; }

    public string? Right { get; }

    public IEnumerable<IAuthorizationRequirement> GetRequirements() => [this];
}

public static class BrandAccessExtensions
{
    /// <summary>The caller belongs to a brand, as owner or staff. The handler reads it from <see cref="IBrandContext"/>.</summary>
    public static TBuilder RequireBrandMember<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new BrandAccessAttribute(ownerOnly: false, right: null));

    public static TBuilder RequireBrandOwner<TBuilder>(this TBuilder builder) where TBuilder : IEndpointConventionBuilder =>
        builder.WithMetadata(new BrandAccessAttribute(ownerOnly: true, right: null));

    /// <summary>The caller's brand has given them this right, or they own it.</summary>
    public static TBuilder RequireBrandRight<TBuilder>(this TBuilder builder, string right)
        where TBuilder : IEndpointConventionBuilder
    {
        if (!BrandRights.All.Contains(right))
            throw new ArgumentOutOfRangeException(nameof(right), right, "Unknown brand right.");

        return builder.WithMetadata(new BrandAccessAttribute(ownerOnly: false, right));
    }
}
