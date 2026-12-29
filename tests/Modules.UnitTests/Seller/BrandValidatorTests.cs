using Origin.Modules.Seller.Features.ChangeBrand;
using Origin.Modules.Seller.Features.RegisterBrand;

namespace Origin.Modules.UnitTests.Seller;

/// <summary>US-008: what the details of a brand must be, when it is registered and when it is changed.</summary>
public sealed class BrandValidatorTests
{
    private static readonly string[] Coffee = ["coffee"];

    // A field that is missing from the request body is null.
    public static TheoryData<string?, string[]?, string?> Details { get; } = new()
    {
        { "Brand", Coffee, null },
        { "  ", Coffee, "name_invalid" },
        { new string('n', 121), Coffee, "name_invalid" },
        { "two\nlines", Coffee, "name_invalid" },
        { "a\0b", Coffee, "name_invalid" },
        { null, Coffee, "name_invalid" },
        { "Brand", null, "categories_invalid" },
        { "Brand", [], "categories_invalid" },
        { "Brand", ["wine"], "categories_invalid" },
        { "Brand", ["tea", "tea"], "categories_invalid" }
    };

    [Fact]
    public void ABrandNeedsANameOnOneLineAndKnownCategories()
    {
        foreach (var row in Details)
        {
            var (name, categories, problem) = row.Data;
            string[] expected = problem is null ? [] : [problem];

            Assert.Equal(expected, new RegisterBrandValidator()
                .Validate(new RegisterBrandCommand(name!, categories!)).Errors.Select(error => error.ErrorCode));
            Assert.Equal(expected, new ChangeBrandValidator()
                .Validate(new ChangeBrandCommand(name!, categories!, 1)).Errors.Select(error => error.ErrorCode));
        }
    }
}
