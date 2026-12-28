using FluentValidation;
using Origin.BuildingBlocks.Security;

namespace Origin.Modules.Seller.Features.Shared;

internal static class RightsValidation
{
    /// <summary>Only the rights that can be given to staff. An empty list is allowed.</summary>
    public static IRuleBuilderOptions<T, IReadOnlyList<string>> StaffRights<T>(
        this IRuleBuilder<T, IReadOnlyList<string>> rule) =>
        rule.Must(values => values is not null
                && values.All(value => BrandRights.All.Contains(value, StringComparer.Ordinal)))
            .WithErrorCode("rights_invalid")
            .WithMessage($"Choose from: {string.Join(", ", BrandRights.All)}.");

    /// <summary>Each right once, in the order of the list of rights.</summary>
    public static string[] Ordered(this IReadOnlyList<string> rights) => [.. BrandRights.All.Where(rights.Contains)];
}
