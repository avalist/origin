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

/// <summary>Synthetic product drafts and submissions, made as the brand portal does it.</summary>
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

    public static async Task<Guid> SubmitListingAsync(this AdminBrowser browser, CompleteProduct product) =>
        (await browser.ExpectAsync(HttpStatusCode.Created, product.Path + "/submit", new { version = product.Version }))
            .GetProperty("id").GetGuid();
}
