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
    public void OnlyACompleteDraftWithActiveTermsCanBePublished()
    {
        var retired = Term("tag");
        retired.Revise(retired.Label, retired: true);
        var draft = Draft();
        draft.Tags.Add(new(draft.BrandId, draft.ProductId, retired.Id));
        draft.Description = " ";
        draft.Variants.Clear();

        var refused = ListingRevision.Publish(draft, [Origin, Use, Taste, retired], "Brand", 1, null, true, Person, Now);

        Assert.Equal(["listing_incomplete", "required", "required", "required"], refused.Errors.Select(error => error.Code));
        Assert.Equal([null, "description", "variants", "tag"], refused.Errors.Select(error => error.Field));
    }

    private static ListingRevision Publish(ProductDraft draft, ListingRevision? previous = null, bool brandHasPassed = true)
    {
        Assert.True(ListingRevision.Publish(draft, [Origin, Use, Format, Taste], "Brand", (previous?.Number ?? 0) + 1,
            previous, brandHasPassed, Person, Now).TryGetValue(out var revision));
        previous?.Replace();
        return revision;
    }

    /// <summary>US-051-AC01 and AC06, US-053-AC01 to AC03.</summary>
    [Fact]
    public void AVersionIsReviewedForAFirstProductOrWhileTheReviewOfThePreviousOneIsOpen()
    {
        var draft = Draft();
        var first = Publish(draft, brandHasPassed: false);
        Assert.Equal(("review", "first_product"), (first.Status, first.ReviewCause));
        Assert.True(first.Refuse(1, "Synthetic reason", Person, Now).IsSuccess);
        Assert.True(first.Unpublish(Person, Now).IsSuccess);

        var second = Publish(draft, first);
        Assert.Equal(("review", "open_review"), (second.Status, second.ReviewCause));
        Assert.Equal("unpublished", first.Status);
        draft.Advance(Now);
        var third = Publish(draft, second);
        Assert.Equal(("review", "open_review", "replaced"), (third.Status, third.ReviewCause, second.Status));

        Assert.True(third.Pass(1, brandIsEligible: true, [Origin], Person, Now).IsSuccess);
        draft.Advance(Now);
        var fourth = Publish(draft, third);
        Assert.Equal(("published", null), (fourth.Status, fourth.ReviewCause));
    }

    /// <summary>US-052-AC02 and AC03.</summary>
    [Fact]
    public void ANewReviewClearsTheDecisionButNotThatTheVersionPassedOnce()
    {
        var revision = Publish(Draft(), brandHasPassed: false);
        Assert.True(revision.Pass(1, brandIsEligible: true, [], Person, Now).IsSuccess);
        Assert.Equal("listing_changed", Assert.Single(revision.StartReview(1, "Synthetic reason", Person, Now).Errors).Code);

        Assert.True(revision.StartReview(2, " Synthetic reason ", Person, Now.AddDays(1)).IsSuccess);

        Assert.Equal(("review", "operator", "Synthetic reason"), (revision.Status, revision.ReviewCause, revision.ReviewReason));
        Assert.Null(revision.DecidedAt);
        Assert.True(revision.Refuse(3, " Synthetic answer ", Person, Now.AddDays(2)).IsSuccess);
        Assert.Equal(("refused", "Synthetic answer", Now), (revision.Status, revision.DecisionReason, revision.PassedAt));
        Assert.True(revision.NeedsReview);
        Assert.Equal("listing_not_published", Assert.Single(revision.StartReview(4, "Synthetic reason", Person, Now).Errors).Code);
    }
}
