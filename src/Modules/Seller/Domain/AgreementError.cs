using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

internal static class AgreementError
{
    /// <summary>What the owner was shown is not the current version.</summary>
    public static Error Changed() =>
        Error.Conflict("agreement_changed", "The agreement has changed. Read the current version and accept it");

    public static Error Placeholder() =>
        Error.Forbidden("agreement_placeholder", "This version is a placeholder and cannot be accepted here");
}
