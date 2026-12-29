using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-010: what an owner accepted can always be shown again.</summary>
public sealed class AgreementVersionsTests
{
    /// <summary>If this fails for a released version, restore its file and add a new version instead.</summary>
    [Fact]
    public void EveryTextStillHasTheFingerprintItWasReleasedWith() =>
        Assert.All(AgreementVersions.Released.All,
            version => Assert.Equal(version.Fingerprint, AgreementVersion.FingerprintOf(version.Text)));

    [Fact]
    public void VersionsCountUpAndTheLastOneIsCurrent()
    {
        var versions = AgreementVersions.Released;

        Assert.Equal(Enumerable.Range(1, versions.All.Count), versions.All.Select(version => version.Number));
        Assert.Equal(versions.All.Count, versions.Current.Number);
    }
}
