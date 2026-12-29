using Origin.Modules.Catalogue.Features.CreateTaxonomyTerm;
using Origin.Modules.Catalogue.Features.UpdateTaxonomyTerm;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class TaxonomyValidatorTests
{
    [Theory]
    [InlineData("coffee", "process", "wet_hulled", true)]
    [InlineData("matcha", "grade", "ceremonial", false)]
    [InlineData("coffee", "process", "Wet Hulled", false)]
    public void ANewTermNeedsAKnownCategoryFieldAndStableCode(string category, string field, string code, bool valid)
    {
        var request = new CreateTaxonomyTermCommand(category, field, code, "ตัวอย่าง");
        Assert.Equal(valid, new CreateTaxonomyTermValidator().Validate(request).IsValid);
    }

    [Theory]
    [InlineData(2, "ล้าง", true)]
    [InlineData(0, "ล้าง", false)]
    [InlineData(2, "  ", false)]
    public void EditingRequiresAnObservedVersionAndNonblankLabel(int version, string label, bool valid)
    {
        var request = new UpdateTaxonomyTermCommand(version, label, true);
        Assert.Equal(valid, new UpdateTaxonomyTermValidator().Validate(request).IsValid);
    }
}
