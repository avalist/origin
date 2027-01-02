using System.Net;
using Microsoft.AspNetCore.Hosting;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Engagement;

/// <summary>Tests of what consumers save and read, with brands that sell.</summary>
public abstract class EngagementTest(DatabaseFixture server) : ConsumerTest(server)
{
    private readonly DatabaseFixture _server = server;

    private protected override void Configure(IWebHostBuilder builder)
    {
        foreach (var (key, value) in _server.FileSettings)
            builder.UseSetting(key, value);
    }

    private protected sealed record Shop(Guid Brand, Guid Product, AdminBrowser Owner)
    {
        public string Favorite => $"favorites/{Product}";
        public string Follow => $"follows/{Brand}";
    }

    /// <summary>A brand with one published product, while everything that needs an approval has one.</summary>
    private protected async Task<Shop> SellAsync()
    {
        await Operator.ApproveAsync("visitor_events");
        await Operator.ApproveAsync("public_publishing");
        return await AddShopAsync("owner");
    }

    private protected async Task<Shop> AddShopAsync(string name)
    {
        var (brand, _, owner) = await Api.ApprovedSellerAsync(Database, Operator, $"{name}-{Run}@example.test");
        var (product, _) = await owner.PassedProductAsync(Operator, brand);
        return new Shop(brand, IdOf(product), owner);
    }

    /// <summary>Another product of a brand that is trusted by now.</summary>
    private protected static async Task<(Guid Id, CompleteProduct Product, string Favorite)> AddProductAsync(Shop shop)
    {
        var product = await shop.Owner.CompleteProductAsync();
        await shop.Owner.PublishListingAsync(product);
        return (IdOf(product), product, $"favorites/{IdOf(product)}");
    }

    private protected static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private protected static Task SaveAsync(ConsumerBrowser browser, string path) =>
        browser.PutAsync(path).ExpectAsync(HttpStatusCode.NoContent);

    private protected static Task RemoveAsync(ConsumerBrowser browser, string path) =>
        browser.DeleteAsync(path).ExpectAsync(HttpStatusCode.NoContent);
}
