using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>Synthetic brands, registered as the portal registers them.</summary>
internal static class Brands
{
    public static object Details(string name = "Synthetic brand", params string[] categories) =>
        new { name, categories = categories.Length == 0 ? ["coffee"] : categories };

    public static async Task<Guid> RegisterBrandAsync(this AdminBrowser browser, string name = "Synthetic brand") =>
        (await browser.ExpectAsync(HttpStatusCode.Created, "brands", Details(name))).GetProperty("id").GetGuid();

    public static async Task<(HttpStatusCode Status, string? Code)> ChangeBrandAsync(
        this AdminBrowser browser, Guid id, string name, int version, params string[] categories)
    {
        using var response = await browser.PutAsync($"brands/{id}", new { name, categories, version });
        if (response.StatusCode == HttpStatusCode.NoContent)
            return (response.StatusCode, null);

        var problem = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        return (response.StatusCode, problem.GetProperty("code").GetString());
    }
}
