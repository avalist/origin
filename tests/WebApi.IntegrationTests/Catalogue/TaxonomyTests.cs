using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Origin.BuildingBlocks.Security;
using Origin.BuildingBlocks.Stages;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Catalogue;

public sealed class TaxonomyTests(DatabaseFixture server)
{
    private const string Path = "taxonomy";
    private const string Processes = Path + "?category=coffee&field=process";
    private static readonly object NewProcess = new { category = "coffee", field = "process", code = "wet_hulled", label = "กะเทาะเปียก" };

    [Fact]
    public async Task AnOperatorCanCorrectAndRetireATermWithoutLosingItsIdentityOrHistory()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = new AdminApi(database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());

        var formats = (await browser.GetAsync(Path + "?category=coffee&field=format")).EnumerateArray().ToArray();
        Assert.Equal(["ground", "whole_bean"], formats.Select(term => term.GetProperty("code").GetString()));
        Assert.True(formats[0].GetProperty("requiresGrind").GetBoolean());
        Assert.False(formats[1].GetProperty("requiresGrind").GetBoolean());

        var created = await browser.ExpectAsync(HttpStatusCode.Created, Path, NewProcess);
        var id = created.GetProperty("id").GetGuid();
        var url = $"{Path}/{id}";
        var corrected = await EditAsync(browser, url, new { version = 1, label = "สีเปียก", retired = false });
        Assert.Equal(2, corrected.GetProperty("version").GetInt32());
        var retired = await EditAsync(browser, url, new { version = 2, label = "สีเปียก", retired = true });
        Assert.Equal(3, retired.GetProperty("version").GetInt32());

        var listed = Assert.Single((await browser.GetAsync(Processes)).EnumerateArray(),
            term => term.GetProperty("code").GetString() == "wet_hulled");
        Assert.Equal(id, listed.GetProperty("id").GetGuid());
        Assert.True(listed.GetProperty("retired").GetBoolean());

        // One save can change both. Each change is audited.
        await EditAsync(browser, url, new { version = 3, label = "กะเทาะเปียก", retired = false });
        Assert.Equal(["1 กะเทาะเปียก false", "2 สีเปียก false", "3 สีเปียก true", "4 กะเทาะเปียก false"], await DatabaseFixture.QueryAsync(database.App,
            $"SELECT concat_ws(' ', version, label, retired::text) FROM catalogue.term_history WHERE term_id = '{id}' ORDER BY version"));
        Assert.Equal(["taxonomy_term.created", "taxonomy_term.label_corrected", "taxonomy_term.label_corrected",
                "taxonomy_term.restored", "taxonomy_term.retired"],
            await DatabaseFixture.QueryAsync(database.App,
                $"SELECT action FROM audit.records WHERE target_id = '{id}' AND actor_type = 'operator' ORDER BY action"));
    }

    [Fact]
    public async Task AnOperatorCannotReuseARetiredCodeOrOverwriteANewerEdit()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = new AdminApi(database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());

        var term = await browser.ExpectAsync(HttpStatusCode.Created, Path, NewProcess);
        var url = $"{Path}/{term.GetProperty("id").GetGuid()}";
        await EditAsync(browser, url, new { version = 1, label = "กะเทาะเปียก", retired = true });
        await browser.RefusedAsync(HttpStatusCode.Conflict, "taxonomy_code_used", Path, NewProcess);
        using var stale = await browser.PutAsync(url, new { version = 1, label = "สีเปียก", retired = false });
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        using var changedScope = await browser.PutAsync(url, new { version = 2, label = "สีเปียก", retired = false, category = "tea" });
        Assert.Equal(HttpStatusCode.BadRequest, changedScope.StatusCode);
    }

    [Fact]
    public async Task BrandSessionsAndOperatorsAwaitingMfaCannotManageTaxonomy()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = new AdminApi(database.App);
        var operatorBrowser = await api.PasswordDoneAsync(await api.EnrolledAsync());
        var brand = await api.SignedInAsync(await api.EnrolledAsync("brand@example.test", Area.Brand));

        Assert.Equal(HttpStatusCode.Unauthorized, await api.StatusWithTokenAsync(brand.Token!, Processes, cookie: Area.Brand));
        Assert.Equal(HttpStatusCode.Unauthorized, await operatorBrowser.StatusAsync(Processes));
        using var mutation = await operatorBrowser.PostAsync(Path, NewProcess);
        Assert.Equal(HttpStatusCode.Unauthorized, mutation.StatusCode);
    }

    [Fact]
    public async Task AnActiveSessionWithoutTheOperatorRoleCannotManageTaxonomy()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = new AdminApi(database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());
        await DatabaseFixture.ExecuteAsync(database.App, "DELETE FROM identity.user_roles");

        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusAsync(Processes));
        using var mutation = await browser.PostAsync(Path, NewProcess);
        Assert.Equal(HttpStatusCode.Forbidden, mutation.StatusCode);
    }

    [Fact]
    public async Task TaxonomyRoutesAreAbsentOutsideDevelopment()
    {
        await using var database = await server.CreateMigratedAsync();
        using var certificate = new TestCertificate();
        await using var api = new AdminApi(database.App, configure: host => host.UseEnvironment("Production")
            .UseSetting(ApiSecurityExtensions.BrandOriginKey, "https://localhost:3001")
            .UseSetting(ApiSecurityExtensions.StorefrontOriginKey, "https://localhost:3000")
            .UseSetting("DataProtection:CertificatePath", certificate.Path)
            .UseSetting("DataProtection:CertificatePassword", certificate.Password));
        Assert.Equal(HttpStatusCode.NotFound, await api.Browser().StatusAsync(Processes));
    }

    [Fact]
    public async Task RecoveryHoldsTaxonomyEvenForAnOperator()
    {
        await using var database = await server.CreateMigratedAsync();
        await using var api = new AdminApi(database.App, configure: host => host.UseSetting(RecoverySettings.HoldKey, "on"));
        var browser = await api.SignedInAsync(await api.EnrolledAsync());
        Assert.Equal(HttpStatusCode.Forbidden, await browser.StatusAsync(Processes));
    }

    private static async Task<JsonElement> EditAsync(AdminBrowser browser, string url, object body)
    {
        using var response = await browser.PutAsync(url, body);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
    }
}
