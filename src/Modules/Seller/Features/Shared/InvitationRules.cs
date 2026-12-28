using System.Net.Mail;
using FluentValidation;
using Origin.Modules.Seller.Domain;

namespace Origin.Modules.Seller.Features.Shared;

internal sealed record IssuedInvitation(Guid Id, DateTimeOffset ExpiresAt);

internal static class InvitationRules
{
    public static IRuleBuilderOptions<T, string> InvitedAddress<T>(this IRuleBuilder<T, string> rule) =>
        rule.Must(value => value?.Trim() is { Length: > 0 and <= Invitation.EmailLength } email
                && !email.Any(character => char.IsControl(character) || char.IsWhiteSpace(character))
                && MailAddress.TryCreate(email, out var address) && address.Address == email)
            .WithErrorCode("email_invalid").WithMessage("Give one email address.");
}
