namespace Origin.Modules.Identity.Domain;

/// <summary>
/// The account of a person at a provider. The provider's own user ID identifies it, never the email. A class, so that
/// no generated text shows it.
/// </summary>
internal sealed class ProviderAccount(string provider, string subject, string? email)
{
    public const int ProviderLength = 16;

    public const int SubjectLength = 255;

    public string Provider => provider;

    /// <summary>The user ID at the provider.</summary>
    public string Subject => subject;

    /// <summary>Lower case. Null unless the provider says that it checked it.</summary>
    public string? Email => email;

    /// <summary>Reads what a provider answered. Null if the user ID is missing or too long.</summary>
    /// <param name="claim">Gives the value of a claim, or null.</param>
    /// <param name="isEmail">Whether a text is one email address.</param>
    public static ProviderAccount? Read(string provider, Func<string, string?> claim, Func<string, bool> isEmail)
    {
        if (claim("sub") is not { Length: > 0 and <= SubjectLength } subject)
            return null;

        // We do not ask the others for an email, so one that they send does not count either.
        var isChecked = provider switch
        {
            ConsumerProvider.Google => IsTrue(claim("email_verified")),
            ConsumerProvider.Microsoft => claim("xms_edov") is var checkedDomain && (IsTrue(checkedDomain) || checkedDomain == "1"),
            _ => false
        };
        return new ProviderAccount(provider, subject,
            isChecked && claim("email") is { } email && isEmail(email) ? Consumer.NormalizeEmail(email) : null);
    }

    public bool IsSameAs(ProviderAccount other) => Provider == other.Provider && Subject == other.Subject;

    private static bool IsTrue(string? value) => string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
}
