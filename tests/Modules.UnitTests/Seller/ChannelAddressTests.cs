using Origin.Modules.Seller.Domain;

namespace Origin.Modules.UnitTests.Seller;

public sealed class ChannelAddressTests
{
    /// <summary>US-014-AC05: the same page always gets the same form.</summary>
    [Theory]
    [InlineData("website", " HTTPS://Shop.Example.COM ", "https://shop.example.com/")]
    [InlineData("website", "https://example.com/A/b?x=1&y=2#top", "https://example.com/A/b?x=1&y=2")]
    [InlineData("other", "https://ร้านกาแฟ.example.com/", "https://xn--12c1ctan9ec9hrc.example.com/")]
    [InlineData("facebook", "https://www.facebook.com/synthetic", "https://www.facebook.com/synthetic")]
    [InlineData("line", "https://page.line.me/synthetic", "https://page.line.me/synthetic")]
    [InlineData("shopee", "https://shopee.co.th/synthetic", "https://shopee.co.th/synthetic")]
    public void AnAddressIsNormalized(string type, string address, string expected)
    {
        Assert.True(ChannelAddress.Normalize(type, address).TryGetValue(out var normalized));
        Assert.Equal(expected, normalized);
    }

    /// <summary>US-014-AC05.</summary>
    [Theory]
    [InlineData("website", null)]
    [InlineData("website", "shop.example.com")]
    [InlineData("website", "http://shop.example.com/")]
    [InlineData("website", "javascript:alert(1)")]
    [InlineData("website", "https:shop.example.com")]
    [InlineData("website", "https://name@shop.example.com/")]
    [InlineData("website", "https://@shop.example.com/")]
    [InlineData("website", "https://shop.example.com:443/")]
    [InlineData("website", "https://shop.example.com:8443/")]
    [InlineData("website", "https://203.0.113.7/")]
    [InlineData("website", "https://3405803783/")]
    [InlineData("website", "https://0xcb.0.0x71.7/")]
    [InlineData("website", "https://[2001:db8::1]/")]
    [InlineData("website", "https://localhost/")]
    [InlineData("website", "https://shop.internal/")]
    [InlineData("website", "https://shop.example.com./")]
    [InlineData("website", "https://shop.example.com\\@facebook.com/")]
    [InlineData("website", "https://shop.example.com/a b")]
    [InlineData("facebook", "https://facebook.com.example.com/synthetic")]
    [InlineData("facebook", "https://notfacebook.com/synthetic")]
    [InlineData("instagram", "https://facebook.com/synthetic")]
    public void AnAddressThatIsUnsafeOrOfAnotherTypeIsRefused(string type, string? address) =>
        Assert.Equal("address_invalid", Assert.Single(ChannelAddress.Normalize(type, address).Errors).Code);

    [Fact]
    public void AnAddressHasAtMost500CharactersInItsStoredForm()
    {
        const string start = "https://example.com/";

        Assert.True(ChannelAddress.Normalize("website", start + new string('a', 480)).IsSuccess);
        Assert.True(ChannelAddress.Normalize("website", start + new string('a', 481)).IsFailure);
        // Each Thai character takes nine characters once it is escaped.
        Assert.True(ChannelAddress.Normalize("website", start + new string('ก', 60)).IsFailure);
    }
}
