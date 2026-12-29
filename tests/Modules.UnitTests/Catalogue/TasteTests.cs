using Origin.Modules.Catalogue.Features.EditProduct;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class TasteTests
{
    [Fact]
    public void OnlyAnEmptyTasteSelectionCanOmitThePrimary()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        Assert.True(Valid([], null));
        Assert.True(Valid([first, second], second));
        Assert.False(Valid([first], null));
        Assert.False(Valid([first], second));
    }

    [Fact]
    public void EachTasteAndTagCanOnlyBeSelectedOnce()
    {
        var taste = Guid.NewGuid();
        var tag = Guid.NewGuid();
        Assert.True(Valid([taste], taste, tag));
        Assert.False(Valid([taste, taste], taste, tag));
        Assert.False(Valid([taste], taste, tag, tag));
    }

    private static bool Valid(Guid[] tastes, Guid? primary, params Guid[] tags)
    {
        var draft = new ProductReplacement(1, "สินค้า", null, null, new(), [], tastes, primary, tags, null, [], null);
        return new EditProductValidator().Validate(new EditProductCommand(Guid.NewGuid(), draft)).IsValid;
    }
}
