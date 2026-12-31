using System.Net;
using System.Net.Http.Headers;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>TF-21 for products: one address, asked again after every change that must stop it.</summary>
public sealed class PublicProductImageTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Reason = "Synthetic reason for the brand";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;
    private CompleteProduct _product = null!;
    private Guid _revision;

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
        (_product, _revision) = await _owner.PassedProductAsync(_operator, _brand);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>TF-21-TC01 and TC02, US-032-AC01 and US-033-AC01.</summary>
    [Fact]
    public async Task AnAddressWorksOnlyWhileThePublishedVersionMayBeShown()
    {
        await GoneAsync(_product.ImageId);
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await ShownAsync(_product.ImageId);

        foreach (var (target, product) in new (string, Guid?)[] { ("product", IdOf(_product)), ("brand", null) })
        {
            var action = await _operator.EnforceAsync(_brand, "restriction", target, product);
            await GoneAsync(_product.ImageId);
            await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
            await ShownAsync(_product.ImageId);
        }

        await _operator.PauseAsync("public_publishing", _brand);
        await GoneAsync(_product.ImageId);
        await _operator.ReopenAsync("public_publishing", 2, _brand);
        await ShownAsync(_product.ImageId);

        var review = Listings.ReviewPath(_brand, _product);
        await _operator.ReviewListingAsync(review, _revision, 2, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await GoneAsync(_product.ImageId);
        await _operator.DecideListingAsync(review, _revision, "passed", version: 3).ExpectAsync(HttpStatusCode.NoContent);
        await ShownAsync(_product.ImageId);

        // An image of the draft is not public before the version that uses it, which then ends the old address.
        var newer = (await _owner.ExpectAsync(HttpStatusCode.OK, _product.Path + "/images", ImageTests.Upload(_product.Version)))
            .GetProperty("imageId").GetGuid();
        await _owner.DeleteAsync($"{_product.Path}/images/{_product.ImageId}?version={_product.Version + 1}")
            .ExpectAsync(HttpStatusCode.OK);
        await GoneAsync(newer);
        await ShownAsync(_product.ImageId);
        await _owner.PublishListingAsync(_product with { Edit = _product.Edit with { Version = _product.Version + 2 } });
        await ShownAsync(newer);
        await GoneAsync(_product.ImageId);

        await _owner.PostAsync(_product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await GoneAsync(newer);
    }

    /// <summary>TF-21-TC03, and an address with the wrong brand or product.</summary>
    [Fact]
    public async Task AnswersAreNeverCachedAndSendTheWholeImageAlsoForARange()
    {
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        var range = new RangeHeaderValue(0, 3);

        using (var shown = await _api.PublicGetAsync(Address(_product.ImageId), range))
        {
            Assert.Equal(HttpStatusCode.OK, shown.StatusCode);
            Assert.Equal(ImageTests.Png, await shown.Content.ReadAsByteArrayAsync(CancellationToken));
            Assert.Equal("image/png", shown.Content.Headers.ContentType?.ToString());
            Assert.True(shown.Headers.CacheControl is { Private: true, NoStore: true });
            Assert.Equal("nosniff", Assert.Single(shown.Headers.GetValues("X-Content-Type-Options")));
            var key = Assert.Single(await DatabaseFixture.QueryAsync(Database.App, "SELECT object_key FROM catalogue.images"));
            Assert.DoesNotContain(key, shown.Headers.ToString() + shown.Content.Headers, StringComparison.Ordinal);
        }

        var (otherBrand, _, _) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await _operator.ApproveAsync("public_publishing", brandId: otherBrand);
        foreach (var path in (string[])
                 [
                     $"brands/{otherBrand}/products/{IdOf(_product)}/images/{_product.ImageId}",
                     $"brands/{_brand}/products/{Guid.CreateVersion7()}/images/{_product.ImageId}",
                     $"brands/{Guid.CreateVersion7()}/products/{IdOf(_product)}/images/{_product.ImageId}"
                 ])
        {
            await _api.PublicGetAsync(path).ExpectAsync(HttpStatusCode.NotFound, "image_unknown");
        }

        await _operator.EnforceAsync(_brand, "restriction", "brand");
        using var refused = await _api.PublicGetAsync(Address(_product.ImageId), range);
        Assert.True(refused.Headers.CacheControl is { Private: true, NoStore: true });
        Assert.Equal("nosniff", Assert.Single(refused.Headers.GetValues("X-Content-Type-Options")));
        await refused.ExpectAsync(HttpStatusCode.NotFound);
    }

    private string Address(Guid image) => $"brands/{_brand}/products/{IdOf(_product)}/images/{image}";

    private async Task ShownAsync(Guid image)
    {
        using var response = await _api.PublicGetAsync(Address(image));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private Task GoneAsync(Guid image) =>
        _api.PublicGetAsync(Address(image)).ExpectAsync(HttpStatusCode.NotFound, "image_unknown");

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);
}
