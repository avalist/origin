using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>Synthetic brands, registered as the portal registers them.</summary>
internal static class Brands
{
    public static object Details(string name = "Synthetic brand", params string[] categories) =>
        new { name, categories = categories.Length == 0 ? ["coffee"] : categories };

    public static async Task<Guid> RegisterBrandAsync(this AdminBrowser browser, string name = "Synthetic brand") =>
        (await browser.ExpectAsync(HttpStatusCode.Created, "brands", Details(name))).GetProperty("id").GetGuid();

    /// <summary>Puts an account in a brand without an invitation.</summary>
    public static async Task JoinBrandAsync(
        this TestDatabase database, Guid brand, string email, string role, params string[] rights)
    {
        var id = Guid.CreateVersion7();
        await DatabaseFixture.ExecuteAsync(database.App, $"""
            INSERT INTO seller.memberships (id, brand_id, account_id, role, started_at, version)
            SELECT '{id}', '{brand}', id, '{role}', now(), 1 FROM identity.users WHERE email = '{email}'
            """);
        foreach (var right in rights)
        {
            await DatabaseFixture.ExecuteAsync(database.App,
                $"""INSERT INTO seller.membership_rights (brand_id, membership_id, "right") VALUES ('{brand}', '{id}', '{right}')""");
        }
    }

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
