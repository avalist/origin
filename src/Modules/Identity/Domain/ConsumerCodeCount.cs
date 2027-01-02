namespace Origin.Modules.Identity.Domain;

/// <summary>
/// One code that was sent, for the limit of its address. It names no account and outlives a deletion, or anyone could
/// reset the limit of somebody else's address by deleting the account that asked. It goes after a day, like the code.
/// </summary>
internal sealed class ConsumerCodeCount
{
    /// <summary>That of the code.</summary>
    public required Guid Id { get; init; }

    /// <summary>Keyed, because whoever reads the table could find a plain hash by trying addresses.</summary>
    public required byte[] AddressHash { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }
}
