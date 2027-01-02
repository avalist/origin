using Origin.Modules.Catalogue.Domain;
using Origin.Modules.Catalogue.Features.CreateProduct;
using Origin.Modules.Catalogue.Features.EditProduct;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class ProductTests
{
    /// <summary>US-058-AC05. Null is a product that had no restock before.</summary>
    [Theory]
    [InlineData(24, null, true)]
    [InlineData(23, null, false)]
    [InlineData(24, 168, true)]
    [InlineData(24, 167, false)]
    public void ARestockNeedsADayWithoutStockAndAWeekSinceTheLast(int hoursMissing, int? hoursSinceLast, bool expected)
    {
        var now = new DateTimeOffset(2027, 1, 2, 3, 0, 0, TimeSpan.Zero);
        var soldOutAt = now.AddHours(-hoursMissing);
        var last = hoursSinceLast is { } hours ? now.AddHours(-hours) : (DateTimeOffset?)null;
        var product = new Product(Guid.NewGuid(), Guid.NewGuid(), "tea");

        // It was never on sale before, however long ago it was created.
        Assert.False(product.IsRestock(onSale: false, now.AddDays(-30), null));
        Assert.False(product.IsRestock(onSale: true, now.AddDays(-20), null));
        Assert.False(product.IsRestock(onSale: false, soldOutAt, last));
        // Another change without stock does not start the day again.
        Assert.False(product.IsRestock(onSale: false, now.AddMinutes(-1), last));

        Assert.Equal(expected, product.IsRestock(onSale: true, now, last));
        Assert.False(product.IsRestock(onSale: true, now.AddDays(30), last));
    }

    [Theory]
    [InlineData("coffee", "น่าน", true)]
    [InlineData("tea", "  ", false)]
    [InlineData("other", "น่าน", false)]
    public void StartingADraftNeedsOnlyATitleAndSupportedCategory(string category, string title, bool valid) =>
        Assert.Equal(valid, new CreateProductValidator().Validate(new CreateProductCommand(category, title)).IsValid);

    [Fact]
    public void DraftTextMayFillItsLimitButNotExceedIt()
    {
        static string[] Refused(int extra)
        {
            static string Text(int length) => new('ก', length);
            var draft = new ProductReplacement(1, Text(200 + extra), Text(5000 + extra), Text(2000 + extra), new(), [],
                [], null, [], Text(1000 + extra), [], null);
            return [.. new CreateProductValidator().Validate(new CreateProductCommand("tea", draft.Title)).Errors
                .Concat(new EditProductValidator().Validate(new EditProductCommand(Guid.NewGuid(), draft)).Errors)
                .Select(error => $"{error.PropertyName} {error.ErrorCode}")];
        }

        Assert.Empty(Refused(0));
        Assert.Equal(["Title text_too_long", "Title text_too_long", "Description text_too_long", "Claims text_too_long",
            "Notes text_too_long"], Refused(1));
    }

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
