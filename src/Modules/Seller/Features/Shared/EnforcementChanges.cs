using Origin.BuildingBlocks.Auditing;
using Origin.BuildingBlocks.Brands;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

/// <summary>What taking and lifting an action share.</summary>
internal static class EnforcementChanges
{
    /// <summary>The actions about one brand, for operators.</summary>
    public const string AdminPath = $"{BrandResponses.Path}/{{id:guid}}/enforcement";

    public static AuditTarget ToAuditTarget(this EnforcementAction action) => new("enforcement_action", action.Id.ToString());

    /// <summary>An action changes once, when it is lifted.</summary>
    public static EnforcementChanged ToChanged(this EnforcementAction action) =>
        new(action.Id, action.LiftedAt is null ? 1 : 2, action.BrandId);
}

/// <summary>
/// <c>Kind</c> is <c>warning</c>, <c>restriction</c> or <c>termination</c>, and <c>Target</c> is <c>brand</c>,
/// <c>product</c>, <c>storefront</c> or <c>update</c>. <c>ProductId</c> and <c>ProductTitle</c>, from that time, are null
/// unless it is a product, and <c>UpdateId</c> and <c>UpdateText</c> unless it is an update.
/// The owner sees <c>Reason</c> and <c>LiftReason</c>, and never <c>Note</c> or who acted.
/// </summary>
internal sealed record EnforcementResponse(
    Guid Id, string Kind, string Target, Guid? ProductId, string? ProductTitle, string Reason, string Note,
    Guid CreatedBy, DateTimeOffset CreatedAt, Guid? LiftedBy, DateTimeOffset? LiftedAt, string? LiftReason,
    Guid? UpdateId, string? UpdateText)
{
    public static EnforcementResponse Of(EnforcementAction row) => new(
        row.Id, row.Kind, row.Target, row.ProductId, row.ProductTitle, row.Reason, row.Note, row.CreatedBy,
        row.CreatedAt, row.LiftedBy, row.LiftedAt, row.LiftReason, row.UpdateId, row.UpdateText);
}
