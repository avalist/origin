using FluentValidation;
using Origin.BuildingBlocks.Messaging;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

internal sealed record IssuedInvitation(Guid Id, DateTimeOffset ExpiresAt);

internal static class InvitationRules
{
    public static IRuleBuilderOptions<T, string> InvitedAddress<T>(this IRuleBuilder<T, string> rule) =>
        rule.OneEmailAddress(Invitation.EmailLength);
}
