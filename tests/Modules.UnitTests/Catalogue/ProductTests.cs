using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.CreateProduct;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class ProductTests
{
    [Theory]
    [InlineData("coffee", "น่าน", true)]
    [InlineData("tea", "  ", false)]
    [InlineData("other", "น่าน", false)]
    public void StartingADraftNeedsOnlyATitleAndSupportedCategory(string category, string title, bool valid) =>
        Assert.Equal(valid, new CreateProductValidator().Validate(new CreateProductCommand(category, title)).IsValid);

    [Theory]
    [InlineData(1, true)]
    [InlineData(100, true)]
    [InlineData(0, false)]
    [InlineData(101, false)]
    public void OnlyChocolateAcceptsACacaoPercentage(int percentage, bool valid)
    {
        var attributes = new AttributesV1(CacaoPercentage: percentage);
        Assert.Equal(valid, attributes.Fits("craft_chocolate"));
        Assert.False(attributes.Fits("coffee"));
    }
}
