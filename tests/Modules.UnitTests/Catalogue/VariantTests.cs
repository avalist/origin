using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class VariantTests
{
    [Theory]
    [InlineData("0.01", 1L)]
    [InlineData("120.5", 12050L)]
    [InlineData("92233720368547758.07", long.MaxValue)]
    [InlineData("92233720368547758.08", null)]
    [InlineData("0", null)]
    [InlineData("-1", null)]
    [InlineData("10.001", null)]
    public void PricesMustConvertExactlyToPositiveSatang(string price, long? expected)
    {
        var variant = new VariantInput(100, Guid.NewGuid(), null, price, "available");
        Assert.Equal(expected, variant.ToSatang());
    }

    [Fact]
    public void AvailabilityFollowsTheHighestPriorityPackRegardlessOfOrder()
    {
        string[] statuses = ["discontinued", "sold_out", "coming_soon", "available"];
        Assert.Null(ProductVariant.DeriveAvailability([]));
        for (var i = 0; i < statuses.Length; i++)
            Assert.Equal(statuses[i], ProductVariant.DeriveAvailability(statuses.Take(i + 1)));
    }
}
