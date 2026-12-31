using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-023-AC01 and AC02: the permanent address of a shop.</summary>
public sealed class ShopSlugTests
{
    [Theory]
    [InlineData("ban-tawan-sai", "ban-tawan-sai")]
    [InlineData(" Synthetic-Roaster-9 ", "synthetic-roaster-9")]
    [InlineData("a12", "a12")]
    [InlineData("a234567890123456789012345678901234567890", "a234567890123456789012345678901234567890")]
    public void AValidSlugIsStoredInSmallLetters(string slug, string expected)
    {
        var brand = Brand();

        Assert.True(brand.ChooseSlug(slug).IsSuccess);

        Assert.Equal(expected, brand.Slug);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("ab")]
    [InlineData("a2345678901234567890123456789012345678901")]
    [InlineData("123-456")]
    [InlineData("-roaster")]
    [InlineData("roaster-")]
    [InlineData("two--hyphens")]
    [InlineData("two words")]
    [InlineData("under_score")]
    [InlineData("roaster/products")]
    [InlineData("ร้านกาแฟ")]
    // The Kelvin sign, which becomes a plain k in small letters.
    [InlineData("\u212Aoffee-house")]
    public void AMalformedSlugIsRefused(string? slug) => AssertRefused("shop_slug_invalid", Brand(), slug, null);

    [Theory]
    [InlineData("products")]
    [InlineData("Coffee-Collective")]
    public void AReservedWordIsRefused(string slug) => AssertRefused("shop_slug_reserved", Brand(), slug, null);

    [Fact]
    public void ASlugIsChosenOnce()
    {
        var brand = Brand();
        brand.ChooseSlug("first-choice");

        Assert.True(brand.ChooseSlug("First-Choice").IsSuccess);
        AssertRefused("shop_slug_fixed", brand, "second-choice", "first-choice");
    }

    private static void AssertRefused(string code, Brand brand, string? slug, string? kept)
    {
        Assert.Equal(code, Assert.Single(brand.ChooseSlug(slug).Errors).Code);
        Assert.Equal(kept, brand.Slug);
    }

    private static Brand Brand() =>
        Origin.Modules.Seller.Domain.Brand.Register("Synthetic brand", ["coffee"], DateTimeOffset.UnixEpoch);
}
