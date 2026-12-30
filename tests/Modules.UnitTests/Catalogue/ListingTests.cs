using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.UnitTests.Catalogue;

public sealed class ListingTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 30, 3, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();
    private static readonly TaxonomyTerm Origin = Term("origin");
    private static readonly TaxonomyTerm Use = Term("intended_use");
    private static readonly TaxonomyTerm Format = Term("format");
    private static readonly TaxonomyTerm Taste = Term("taste");

    private static TaxonomyTerm Term(string field) => new(Guid.NewGuid(), "matcha", field, field, field);

    private static ProductDraft Draft()
    {
        var (brand, product, image) = (Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid());
        return new ProductDraft
        {
            BrandId = brand, ProductId = product, Title = "มัทฉะ", Description = "รายละเอียด", CoverImageId = image,
            PrimaryTaste = Taste.Id, Attributes = new(1, "matcha", new(Origin: Origin.Id, IntendedUse: Use.Id)),
            Tastes = { new(brand, product, Taste.Id) },
            Images = { new ProductImage { BrandId = brand, ProductId = product, Id = image, ContentType = "image/png" } },
            Variants = { new(brand, product, Guid.NewGuid(), 30, Format.Id, null, 59000, "available") }
        };
    }

    [Fact]
    public void OnlyACompleteDraftWithActiveTermsCanBeSubmitted()
    {
        var retired = Term("tag");
        retired.Revise(retired.Label, retired: true);
        var draft = Draft();
        draft.Tags.Add(new(draft.BrandId, draft.ProductId, retired.Id));
        draft.Description = " ";
        draft.Variants.Clear();

        var refused = ListingRevision.Submit(draft, [Origin, Use, Taste, retired], "Brand", 1, Person, Now);

        Assert.Equal(["listing_incomplete", "required", "required", "required"], refused.Errors.Select(error => error.Code));
        Assert.Equal([null, "description", "variants", "tag"], refused.Errors.Select(error => error.Field));
    }

    [Fact]
    public void AWaitingVersionCanBeRecalledOnce()
    {
        Assert.True(ListingRevision.Submit(Draft(), [Origin, Use, Format, Taste], "Brand", 1, Person, Now)
            .TryGetValue(out var revision));

        Assert.True(revision.Recall(Person, Now).IsSuccess);
        Assert.Equal("recalled", revision.Status);
        Assert.Equal("listing_not_waiting", Assert.Single(revision.Recall(Person, Now).Errors).Code);
    }
}
