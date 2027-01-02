namespace Origin.Modules.Identity.Domain;

/// <summary>The one random key behind <see cref="ConsumerCodeCount.AddressHash"/>, made when it is first needed.</summary>
internal sealed class ConsumerAddressKey
{
    public const int OnlyId = 1;

    public required int Id { get; init; }

    /// <summary>Encrypted with Data Protection, so a copy of the database alone does not give it.</summary>
    public required byte[] ProtectedKey { get; init; }
}
