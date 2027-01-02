using System.Net.Mail;
using FluentValidation;

namespace Origin.BuildingBlocks.Messaging;

public static class EmailAddressRule
{
    /// <summary>One address and nothing else. Spaces around it are fine, so the caller trims it.</summary>
    public static IRuleBuilderOptions<T, string> OneEmailAddress<T>(this IRuleBuilder<T, string> rule, int maxLength) =>
        rule.Must(value => IsOneEmailAddress(value, maxLength))
            .WithErrorCode("email_invalid").WithMessage("Give one email address.");

    /// <summary>The same rule for an address that nobody typed.</summary>
    public static bool IsOneEmailAddress(string? value, int maxLength) =>
        value?.Trim() is { Length: > 0 } email && email.Length <= maxLength
        && !email.Any(character => char.IsControl(character) || char.IsWhiteSpace(character))
        && MailAddress.TryCreate(email, out var address) && address.Address == email;
}
