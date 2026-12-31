using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Catalogue;

/// <summary>A draft with nothing missing. <c>Edit</c> saves the same content again.</summary>
internal sealed record CompleteProduct(string Path, Guid ImageId, ProductTests.Replacement Edit)
{
    public int Version => Edit.Version;
}

/// <summary>Synthetic product drafts and versions, made as the brand portal does it.</summary>
internal static class Listings
{
    public static async Task<CompleteProduct> CompleteProductAsync(this AdminBrowser browser)
    {
        var terms = (await browser.GetAsync("products/options")).GetProperty("terms").EnumerateArray()
            .Where(term => term.Text("category") == "tea").ToLookup(term => term.Text("field"), term => term.GetProperty("id").GetGuid());
        var draft = await browser.ExpectAsync(HttpStatusCode.Created, "products", new { category = "tea", title = "ชาตัวอย่าง" });
        var path = $"products/{draft.Text("id")}";
        var image = (await browser.ExpectAsync(HttpStatusCode.OK, path + "/images", ImageTests.Upload(1)))
            .GetProperty("imageId").GetGuid();
        var edit = new ProductTests.Replacement(2, "ชาตัวอย่าง",
            new { origin = terms["origin"].First(), type = terms["type"].First(), processing = terms["processing"].First() },
            [new { grams = 50, format = terms["format"].First(), priceThb = "120.50", availability = "available" }])
        {
            Description = "รายละเอียด", Claims = "Synthetic", Notes = "หอม", Tastes = [.. terms["taste"].Take(2)],
            PrimaryTaste = terms["taste"].First(), Tags = [terms["tag"].First()], ImageIds = [image], CoverImageId = image
        };
        await browser.PutAsync(path, edit).ExpectAsync(HttpStatusCode.OK);
        var pack = (await browser.GetAsync(path)).GetProperty("variants")[0];
        return new CompleteProduct(path, image, edit with { Version = 3, Variants = [pack] });
    }

    public static async Task<Guid> PublishListingAsync(this AdminBrowser browser, CompleteProduct product) =>
        (await browser.ExpectAsync(HttpStatusCode.Created, product.Path + "/publish", new { version = product.Version }))
            .GetProperty("id").GetGuid();

    /// <summary>The owner of a brand that is approved for coffee and tea and has a shop address.</summary>
    public static async Task<(Guid Brand, Operator Account, AdminBrowser Owner)> ApprovedSellerAsync(
        this AdminApi api, TestDatabase database, AdminBrowser admin, string email = "owner@example.test")
    {
        var seller = await api.BrandWithOwnerAsync(database, admin, email);
        await seller.Owner.CompleteDraftAsync();
        await seller.Owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await admin.DecideAsync(seller.Brand, "approved").ExpectAsync(HttpStatusCode.NoContent);
        await seller.Owner.PutAsync("shop-address", new { slug = $"shop-{seller.Brand:N}" }).ExpectAsync(HttpStatusCode.NoContent);
        return seller;
    }

    /// <summary>The product as operators reach it.</summary>
    public static string ReviewPath(Guid brand, CompleteProduct product) =>
        $"brands/{brand}/listings/{product.Path["products/".Length..]}";

    /// <summary>Decides a version in review, as the admin portal does it. The version is 1 unless something happened to it.</summary>
    public static Task<HttpResponseMessage> DecideListingAsync(this AdminBrowser administrator, string reviewPath,
        Guid revision, string decision, string? reason = null, int version = 1) =>
        administrator.PostAsync($"{reviewPath}/revisions/{revision}/decide", new { version, decision, reason });

    /// <summary>Puts a published version into review.</summary>
    public static Task<HttpResponseMessage> ReviewListingAsync(
        this AdminBrowser administrator, string reviewPath, Guid revision, int version, string reason) =>
        administrator.PostAsync($"{reviewPath}/revisions/{revision}/review", new { version, reason });

    /// <summary>A product that passed the review of a first product, so its version is 2 and the brand is trusted.</summary>
    public static async Task<(CompleteProduct Product, Guid Revision)> PassedProductAsync(
        this AdminBrowser owner, AdminBrowser administrator, Guid brand)
    {
        var product = await owner.CompleteProductAsync();
        var revision = await owner.PublishListingAsync(product);
        await administrator.DecideListingAsync(ReviewPath(brand, product), revision, "passed").ExpectAsync(HttpStatusCode.NoContent);
        return (product, revision);
    }
}
