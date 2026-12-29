namespace Origin.Modules.Seller.Domain;

/// <summary>One person's acceptance of one exact version for a brand. Never changed or deleted.</summary>
internal sealed class AgreementAcceptance
{
    private AgreementAcceptance()
    {
    }

    public Guid Id { get; private init; }
    public Guid BrandId { get; private init; }
    public int AgreementVersion { get; private init; }
    public string Fingerprint { get; private init; } = null!;
    public Guid AccountId { get; private init; }
    public DateTimeOffset AcceptedAt { get; private init; }

    public static AgreementAcceptance Of(AgreementVersion version, Guid brandId, Guid accountId, DateTimeOffset now) => new()
    {
        Id = Guid.CreateVersion7(now),
        BrandId = brandId,
        AgreementVersion = version.Number,
        Fingerprint = version.Fingerprint,
        AccountId = accountId,
        AcceptedAt = now
    };
}
