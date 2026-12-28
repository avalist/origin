using FluentValidation;

namespace Origin.Modules.Seller.Features.Shared;

internal static class InvitationTokenRules
{
    /// <summary>Only bounds the input. Whether the token works is decided by looking it up.</summary>
    public static IRuleBuilderOptions<T, string> InvitationToken<T>(this IRuleBuilder<T, string> rule) =>
        rule.NotEmpty().MaximumLength(128);
}
