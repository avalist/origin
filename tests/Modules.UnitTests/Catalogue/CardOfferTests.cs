using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.UnitTests.Catalogue;

/// <summary>US-024-AC05: which price or word a product card shows.</summary>
public sealed class CardOfferTests
{
    [Fact]
    public void TheLowestPriceOfTheAvailableSizesIsShown()
    {
        var offer = CardOffer.Of([Size(48000, "available"), Size(32000, "available"), Size(9000, "sold_out")]);

        Assert.Equal(new CardOffer("available", 32000, PricesDiffer: true), offer);
    }

    [Fact]
    public void PricesDifferOnlyAmongAvailableSizes()
    {
        var offer = CardOffer.Of([Size(32000, "available"), Size(32000, "available"), Size(48000, "coming_soon")]);

        Assert.Equal(new CardOffer("available", 32000, PricesDiffer: false), offer);
    }

    [Theory]
    [InlineData("coming_soon", "sold_out", "coming_soon")]
    [InlineData("sold_out", "discontinued", "sold_out")]
    public void WithoutAnAvailableSizeThereIsAWordAndNoPrice(string first, string second, string expected) =>
        Assert.Equal(new CardOffer(expected, null, PricesDiffer: false),
            CardOffer.Of([Size(32000, first), Size(48000, second)]));

    [Fact]
    public void AProductWithOnlyDiscontinuedSizesHasNoCard() =>
        Assert.Null(CardOffer.Of([Size(32000, "discontinued"), Size(48000, "discontinued")]));

    private static Offer Size(long satang, string availability) => new(Guid.NewGuid(), satang, availability);
}
