using Origin.Modules.Content.Domain;

namespace Origin.Modules.UnitTests.Content;

/// <summary>TF-11-TC06 and TC07: which requests to publish are acknowledged.</summary>
public sealed class PublicationTests
{
    private static readonly DateTimeOffset Now = new(2030, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Brand = Guid.NewGuid();
    private const string Hash = "hash";

    [Fact]
    public void TheRequestedVersionIsAcknowledgedOnce()
    {
        var (storefront, version) = Saved();
        var publication = storefront.Request(Guid.NewGuid(), Now);

        Assert.True(Decide(storefront, publication, version, Now.AddMinutes(1)));
        Assert.Equal((PublicationStatus.Acknowledged, null, Now.AddMinutes(1)),
            (publication.Status, publication.FailureCode, publication.FinishedAt));
        Assert.Equal(publication.Id, storefront.AcknowledgedPublicationId);

        // Neither a repeat nor the overdue event changes it.
        Assert.False(Decide(storefront, publication, version, Now.AddMinutes(2)));
        Assert.False(publication.Fail(PublicationFailure.NotAcknowledged, Now + Publication.Deadline));
        Assert.Equal((PublicationStatus.Acknowledged, Now.AddMinutes(1)), (publication.Status, publication.FinishedAt));
    }

    [Fact]
    public void ASupersededRequestIsIgnoredAndTheNewerOneIsAcknowledged()
    {
        var (storefront, version) = Saved();
        var first = storefront.Request(Guid.NewGuid(), Now);
        first.Supersede(Now);
        var second = storefront.Request(Guid.NewGuid(), Now);

        Assert.False(Decide(storefront, first, version, Now));
        Assert.Equal(PublicationStatus.Superseded, first.Status);
        Assert.Null(storefront.AcknowledgedPublicationId);
        Assert.True(Decide(storefront, second, version, Now));
        Assert.Equal(second.Id, storefront.AcknowledgedPublicationId);
    }

    public static TheoryData<string, string> Failures { get; } = new()
    {
        { "other brand", PublicationFailure.ContentInvalid },
        { "other hash", PublicationFailure.ContentInvalid },
        { "missing", PublicationFailure.ContentInvalid },
        { "refused", PublicationFailure.ActivityUnavailable },
        { "late", PublicationFailure.NotAcknowledged }
    };

    [Theory]
    [MemberData(nameof(Failures))]
    public void AFailedRequestKeepsTheEarlierAcknowledgedVersion(string problem, string code)
    {
        var (storefront, version) = Saved();
        var earlier = storefront.Request(Guid.NewGuid(), Now);
        Decide(storefront, earlier, version, Now);
        var publication = storefront.Request(Guid.NewGuid(), Now);

        var stored = problem switch
        {
            "other brand" => new StoredContent(Guid.NewGuid(), Hash),
            "other hash" => new StoredContent(Brand, "other"),
            "missing" => null,
            _ => new StoredContent(Brand, Hash)
        };
        Assert.True(storefront.Decide(publication, version, problem == "refused" ? code : null, stored,
            problem == "late" ? Now + Publication.Deadline : Now));

        Assert.Equal((PublicationStatus.Failed, code), (publication.Status, publication.FailureCode));
        Assert.Equal(earlier.Id, storefront.AcknowledgedPublicationId);
    }

    private static (Storefront Storefront, StorefrontVersion Version) Saved()
    {
        var storefront = new Storefront { BrandId = Brand };
        return (storefront, storefront.Record(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), Hash, 1, Guid.NewGuid(), Now));
    }

    private static bool Decide(Storefront storefront, Publication publication, StorefrontVersion version, DateTimeOffset now) =>
        storefront.Decide(publication, version, null, new StoredContent(Brand, Hash), now);
}
