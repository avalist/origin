using System.Linq.Expressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class EnforcementKind
{
    /// <summary>Tells the owner something and hides nothing.</summary>
    public const string Warning = "warning";

    /// <summary>Hides the target. On a brand, the portals call it a suspension.</summary>
    public const string Restriction = "restriction";

    /// <summary>Hides a brand, as a restriction does.</summary>
    public const string Termination = "termination";

    public static IReadOnlyList<string> All { get; } = [Warning, Restriction, Termination];
}

internal static class EnforcementTarget
{
    public const string Brand = "brand";
    public const string Product = "product";
    public const string Storefront = "storefront";
    public const string Update = "update";

    public static IReadOnlyList<string> All { get; } = [Brand, Product, Storefront, Update];
}

/// <summary>
/// What an operator did about a brand, one of its products or updates, or its storefront. Each action stands alone, and only
/// an operator lifts it. Nothing else about it ever changes.
/// </summary>
internal sealed class EnforcementAction
{
    public const int NoteLength = 2000;
    public const int ProductTitleLength = 200;
    public const int UpdateTextLength = 500;

    public Guid Id { get; init; }
    public Guid BrandId { get; init; }
    public required string Kind { get; init; }
    public required string Target { get; init; }

    /// <summary>Set only when the target is a product.</summary>
    public Guid? ProductId { get; init; }

    /// <summary>The title of the latest version of the product at that time.</summary>
    public string? ProductTitle { get; init; }

    /// <summary>Set only when the target is an update.</summary>
    public Guid? UpdateId { get; init; }

    /// <summary>The text of the update at that time. The brand may have edited or deleted it since.</summary>
    public string? UpdateText { get; init; }

    /// <summary>Shown to the owner.</summary>
    public required string Reason { get; init; }

    /// <summary>The evidence. Only for operators.</summary>
    public required string Note { get; init; }

    public Guid CreatedBy { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid? LiftedBy { get; private set; }
    public DateTimeOffset? LiftedAt { get; private set; }

    /// <summary>Shown to the owner.</summary>
    public string? LiftReason { get; private set; }

    /// <summary>The actions that hide their target now. A warning is never one of them.</summary>
    public static Expression<Func<EnforcementAction, bool>> IsActive { get; } =
        row => row.LiftedAt == null && row.Kind != EnforcementKind.Warning;

    /// <summary>Whether this kind of action can be taken on this target. Exactly a product and an update need their ID.</summary>
    public static bool IsPossible(string? kind, string? target, Guid? productId, Guid? updateId) =>
        kind is not null && EnforcementKind.All.Contains(kind)
        && target is not null && EnforcementTarget.All.Contains(target)
        && (kind != EnforcementKind.Termination || target == EnforcementTarget.Brand)
        && productId.HasValue == (target == EnforcementTarget.Product)
        && updateId.HasValue == (target == EnforcementTarget.Update);

    /// <summary>Fails for a warning, and for an action that was lifted before.</summary>
    public Result Lift(string reason, Guid operatorId, DateTimeOffset now)
    {
        if (Kind == EnforcementKind.Warning || LiftedAt is not null)
            return EnforcementError.Ended();

        (LiftedBy, LiftedAt, LiftReason) = (operatorId, now, reason.Trim());
        return Result.Success();
    }
}

internal static class EnforcementError
{
    /// <summary>The same for an action on another brand.</summary>
    public static Error Unknown() => Error.NotFound("enforcement_unknown", "The action does not exist");

    /// <summary>The same for a product of another brand and one that was never published.</summary>
    public static Error ProductUnknown() => Error.NotFound("product_unknown", "The brand never published this product");

    /// <summary>The same for an update of another brand and one that was deleted.</summary>
    public static Error UpdateUnknown() => Error.NotFound("update_unknown", "The update does not exist");

    public static Error Exists() =>
        Error.Conflict("enforcement_exists", "The same action on this target is active already");

    public static Error Ended() => Error.Conflict("enforcement_ended", "The action has no effect that can be lifted");
}
