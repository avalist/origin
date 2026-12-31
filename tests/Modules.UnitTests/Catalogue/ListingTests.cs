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

    private static Offer Offered(ProductVariant row, long satang, string availability = "available") =>
        new(row.Id, satang, availability);

    /// <summary>US-063-AC01 and AC04. Price and availability follow separately.</summary>
    [Fact]
    public void ADraftFollowsALiveChangeExceptWhereAValueWaits()
    {
        var draft = Draft();
        draft.Variants.Add(new(draft.BrandId, draft.ProductId, Guid.NewGuid(), 100, Format.Id, null, 150000, "available"));
        var revision = Publish(draft);
        var (first, second) = (draft.Variants[0], draft.Variants[1]);

        Assert.True(revision.ChangeOffers(1, [Offered(second, 150000), Offered(first, 60000)], draft, Now).TryGetValue(out var changes));
        Assert.Equal([new OfferChange(Offered(first, 59000), Offered(first, 60000))], changes);
        Assert.Equal((60000, 59000), (first.Satang, revision.Variants.Single(row => row.Id == first.Id).Satang));
        Assert.Equal((draft.Version, 2, 1), (revision.DraftVersion, revision.OffersVersion, revision.Version));

        // The person now prepares another price for the second pack.
        draft.Variants[1] = second = new(draft.BrandId, draft.ProductId, second.Id, 100, Format.Id, null, 170000, "available");
        draft.Advance(Now);
        Assert.True(revision.ChangeOffers(2, [Offered(first, 61000), Offered(second, 155000, "sold_out")], draft, Now).IsSuccess);

        Assert.Equal((61000, 170000, "sold_out"), (first.Satang, second.Satang, second.Availability));
        Assert.NotEqual(draft.Version, revision.DraftVersion);
    }

    /// <summary>US-063-AC02 and AC03. A refused change and one without a difference leave everything as it was.</summary>
    [Fact]
    public void LiveValuesNeedEveryVariantOnceAndTheValuesThatThePersonSaw()
    {
        var draft = Draft();
        draft.Variants.Add(new(draft.BrandId, draft.ProductId, Guid.NewGuid(), 100, Format.Id, null, 150000, "available"));
        var revision = Publish(draft);
        var (first, second) = (Offered(draft.Variants[0], 1), Offered(draft.Variants[1], 1));

        foreach (var offers in (Offer[][])[[], [first], [first, first], [first, second, second], [first, second with { VariantId = Guid.NewGuid() }]])
            Assert.Equal("offers_invalid", Assert.Single(revision.ChangeOffers(1, offers, draft, Now).Errors).Code);
        Assert.Equal("listing_changed", Assert.Single(revision.ChangeOffers(2, [first, second], draft, Now).Errors).Code);
        Assert.True(revision.ChangeOffers(1, [first with { Satang = 59000 }, second with { Satang = 150000 }], draft, Now)
            .TryGetValue(out var none));

        Assert.Empty(none);
        Assert.Equal((1, 0), (revision.OffersVersion, draft.Version));
        Assert.All(revision.Variants, row => Assert.Null(row.Offer));
        Assert.True(revision.Unpublish(Person, Now).IsSuccess);
        Assert.Equal("listing_not_published", Assert.Single(revision.ChangeOffers(1, [first, second], draft, Now).Errors).Code);
    }
}
