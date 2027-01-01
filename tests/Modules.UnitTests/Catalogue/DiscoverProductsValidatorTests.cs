using Origin.Modules.Catalogue.Features.DiscoverProducts;

namespace Origin.Modules.UnitTests.Catalogue;

/// <summary>US-028-AC06 and TF-15-TC03: the limits of a search.</summary>
public sealed class DiscoverProductsValidatorTests
{
    public static TheoryData<string, object> Refused => new()
    {
        { "too long", new DiscoverProductsQuery(Q: new string('a', 101)) },
        { "too many words", new DiscoverProductsQuery(Q: "a b c d e f g h,i") },
        { "no text", new DiscoverProductsQuery(Q: "a\0b") },
        { "too many values", new DiscoverProductsQuery(Tag: [.. Enumerable.Range(0, 21).Select(i => $"tag_{i}")]) },
        { "not a number", new DiscoverProductsQuery(MinPrice: "cheap") },
        { "not whole", new DiscoverProductsQuery(MaxPrice: "99.50") },
        { "too much", new DiscoverProductsQuery(MaxPrice: "1000001") },
        { "lowest above highest", new DiscoverProductsQuery(MinPrice: "300", MaxPrice: "200") },
        { "unknown order", new DiscoverProductsQuery(Sort: "sponsored") },
        { "page", new DiscoverProductsQuery(Page: 501) }
    };

    [Theory]
    [MemberData(nameof(Refused))]
    public void AnUnusableSearchIsRefused(string reason, object query)
    {
        var error = Assert.Single(new DiscoverProductsValidator().Validate((DiscoverProductsQuery)query).Errors);

        Assert.True(error.ErrorCode == "search_invalid", reason);
    }

    [Fact]
    public void TheLimitsThemselvesAndEmptyFieldsAreAccepted()
    {
        var validator = new DiscoverProductsValidator();

        Assert.True(validator.Validate(new DiscoverProductsQuery(Q: "a b c d e f g h", MinPrice: "0", MaxPrice: "1000000",
            Sort: "price", Page: 500)).IsValid);
        Assert.True(validator.Validate(new DiscoverProductsQuery(Q: "", MinPrice: "", MaxPrice: "", Sort: "")).IsValid);
    }
}
