using System.Globalization;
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

    private static ListingRevision Waiting()
    {
        Assert.True(ListingRevision.Submit(Draft(), [Origin, Use, Format, Taste], "Brand", 1, Person, Now)
            .TryGetValue(out var revision));
        return revision;
    }

    /// <summary>US-052-AC01. It is 10:00 on 30 December in Thailand, so 12 months end during 30 December 2027.</summary>
    [Theory]
    [InlineData(null, "2027-12-30T03:00:00Z")]
    [InlineData("2026-12-30", "2026-12-30T17:00:00Z")]
    [InlineData("2027-12-29", "2027-12-29T17:00:00Z")]
    [InlineData("2026-12-29", null)]
    [InlineData("2027-12-30", null)]
    public void AnApprovalLastsUntilTheEndOfItsLastDayAndAtMostTwelveMonths(string? endsOn, string? validUntil)
    {
        var revision = Waiting();
        DateOnly? day = endsOn is null ? null : DateOnly.Parse(endsOn, CultureInfo.InvariantCulture);

        var approved = revision.Approve(1, day, brandIsEligible: true, [Origin, Taste], Person, Now);

        Assert.Equal(new DateOnly(2027, 12, 29), ListingApproval.LatestEndsOn(Now));
        if (validUntil is null)
        {
            Assert.Equal("ends_on_invalid", Assert.Single(approved.Errors).Code);
            Assert.Equal("submitted", revision.Status);
            return;
        }
        var end = DateTimeOffset.Parse(validUntil, CultureInfo.InvariantCulture);
        Assert.Equal(("approved", end), (revision.Status, revision.Approval!.ValidUntil));
        Assert.Equal("valid", revision.Approval.StateAt(end.AddTicks(-1), brandIsEligible: true));
        Assert.Equal("brand_not_eligible", revision.Approval.StateAt(end.AddTicks(-1), brandIsEligible: false));
        Assert.Equal("expired", revision.Approval.StateAt(end, brandIsEligible: true));
    }

    /// <summary>US-052-AC05.</summary>
    [Fact]
    public void OnlyAnApprovalThatCountsCanBeWithdrawn()
    {
        var revision = Waiting();
        Assert.Equal("listing_not_approved", Assert.Single(revision.Withdraw("Synthetic reason", Person, Now).Errors).Code);
        Assert.True(revision.Approve(1, null, brandIsEligible: true, [], Person, Now).IsSuccess);

        Assert.True(revision.Withdraw(" Synthetic reason ", Person, Now).IsSuccess);

        Assert.Equal("withdrawn", revision.Approval!.StateAt(Now, brandIsEligible: true));
        Assert.Equal("Synthetic reason", revision.Approval.EndReason);
        Assert.Equal("listing_not_approved", Assert.Single(revision.Withdraw("Synthetic reason", Person, Now).Errors).Code);
    }
}
