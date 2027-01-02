using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using Origin.WebApi.IntegrationTests.Seller;

namespace Origin.WebApi.IntegrationTests.Campaigns;

/// <summary>A product with the version that an operator saw.</summary>
internal sealed record SeenProduct(Guid Id, Guid RevisionId);

/// <summary>Synthetic campaigns, sent as the brand portal sends them.</summary>
internal static class CampaignRequests
{
    public const string Launch = "product_launch";
    public const string Featured = "featured_product";
    public const string Spotlight = "brand_spotlight";
    public const string Seasonal = "seasonal_collection";

    /// <summary>A day in Bangkok, counted from today.</summary>
    public static DateOnly Day(this AdminApi api, int fromToday) =>
        DateOnly.FromDateTime(api.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime).AddDays(fromToday);

    public static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    /// <summary>Lets the brand be seen and ask for campaigns.</summary>
    public static async Task OpenCampaignsAsync(this AdminBrowser administrator, Guid brand)
    {
        await administrator.ApproveAsync("public_publishing", brandId: brand);
        await administrator.ApproveAsync("campaigns", brandId: brand);
    }

    /// <summary>Saves a request and returns its ID. Its version is 1.</summary>
    public static async Task<Guid> SavedCampaignAsync(
        this AdminBrowser owner, string type, Guid product, DateOnly firstDay, int days = 7) =>
        (await owner.ExpectAsync(HttpStatusCode.Created, "campaigns", new { type, productIds = (Guid[])[product], firstDay, days }))
            .GetProperty("id").GetGuid();

    public static Task<HttpResponseMessage> SendCampaignAsync(this AdminBrowser owner, Guid campaign, int version = 1) =>
        owner.PostAsync($"campaigns/{campaign}/send", new { version });

    /// <summary>Saves and sends a request and returns its ID. Its version is 2.</summary>
    public static async Task<Guid> SentCampaignAsync(
        this AdminBrowser owner, string type, Guid product, DateOnly firstDay, int days = 7)
    {
        var campaign = await owner.SavedCampaignAsync(type, product, firstDay, days);
        await owner.SendCampaignAsync(campaign).ExpectAsync(HttpStatusCode.OK);
        return campaign;
    }

    /// <param name="action"><c>send</c>, <c>take-back</c> or <c>cancel</c>.</param>
    public static Task<HttpResponseMessage> WithdrawAsync(this AdminBrowser owner, Guid campaign, string action, int version) =>
        owner.PostAsync($"campaigns/{campaign}/{action}", new { version });

    /// <summary>A sent request as operators reach it.</summary>
    public static string ReviewPath(Guid brand, Guid campaign) => $"brands/{brand}/campaigns/{campaign}";

    public static Task<HttpResponseMessage> DecideCampaignAsync(this AdminBrowser administrator, Guid brand, Guid campaign,
        string decision, string? reason = null, int version = 2, SeenProduct[]? products = null,
        int? seasonVersion = null) =>
        administrator.PostAsync($"{ReviewPath(brand, campaign)}/decide", new { version, decision, reason, products, seasonVersion });

    /// <summary>Approves exactly what the page of the request shows.</summary>
    public static async Task ApproveCampaignAsync(this AdminBrowser administrator, Guid brand, Guid campaign, int version = 2) =>
        await (await administrator.ApprovingAsync(brand, campaign, version))().ExpectAsync(HttpStatusCode.NoContent);

    /// <summary>Opens the page of the request now, to approve what it shows later.</summary>
    public static async Task<Func<Task<HttpResponseMessage>>> ApprovingAsync(
        this AdminBrowser administrator, Guid brand, Guid campaign, int version = 2)
    {
        var page = await administrator.GetAsync(ReviewPath(brand, campaign));
        var products = page.GetProperty("products").EnumerateArray()
            .Select(row => new SeenProduct(row.GetProperty("id").GetGuid(), row.GetProperty("revisionId").GetGuid())).ToArray();
        var season = page.GetProperty("season");
        int? seasonVersion = season.ValueKind == JsonValueKind.Null ? null : season.GetProperty("version").GetInt32();
        return () => administrator.DecideCampaignAsync(
            brand, campaign, "approved", version: version, products: products, seasonVersion: seasonVersion);
    }

    /// <summary>The fields that a refusal names, each with its code.</summary>
    public static IEnumerable<string> Fields(this JsonElement problem) =>
        problem.GetProperty("errors").EnumerateObject()
            .Select(field => $"{field.Name} {Assert.Single(field.Value.EnumerateArray()).Text("code")}");
}
