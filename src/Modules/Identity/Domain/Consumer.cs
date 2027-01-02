namespace Origin.Modules.Identity.Domain;

/// <summary>
/// The account of a visitor. It holds no name or picture, and is separate from every operator and brand account, also
/// with the same email.
/// </summary>
internal sealed class Consumer
{
    public const int EmailLength = 254;

    public required Guid Id { get; init; }

    /// <summary>Lower case, and stored only after it was confirmed.</summary>
    public string? Email { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}
