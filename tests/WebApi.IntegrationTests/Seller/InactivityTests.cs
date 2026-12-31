using System.Globalization;
using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>
/// US-020, US-054 and US-055: the products of a brand that nobody uses are hidden until it confirms. No worker runs here.
/// </summary>
public sealed class InactivityTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private const string Confirm = "activity/confirm";

    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private AdminBrowser _operator = null!;
    private Operator _ownerAccount = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    private DateOnly Today => DateOnly.FromDateTime(_api.Clock.GetUtcNow().ToOffset(TimeSpan.FromHours(7)).DateTime);

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operator = await _api.SignedInAsync(await _api.EnrolledAsync());
        (_brand, _ownerAccount, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-055-AC01, US-054-AC01, and US-020-AC01 to AC03.</summary>
    [Fact]
    public async Task OneConfirmationShowsWhatNothingElseHides()
    {
        var (shown, _) = await _owner.PassedProductAsync(_operator, _brand);
        var restricted = await PublishedProductAsync();
        var unpublished = await PublishedProductAsync();
        await _operator.EnforceAsync(_brand, "restriction", "product", IdOf(restricted));
        await _owner.PostAsync(unpublished.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await _owner.AddChannelAsync();

        await LastActiveAsync(90);
        Assert.Equal([IdOf(shown)], await PublishedAsync());
        Assert.Equal(HttpStatusCode.OK, await ImageAsync(shown));

        await LastActiveAsync(91);
        Assert.Empty(await PublishedAsync());
        Assert.Equal(HttpStatusCode.NotFound, await ImageAsync(shown));
        Assert.Single((await AskAsync<IVerifiedBrands, VerifiedBrand?>(
            brands => brands.FindAsync(_brand, CancellationToken)))!.Facts.Channels);
        Assert.False((await AskAsync<IRestrictions, BrandRestrictions>(
            restrictions => restrictions.FindAsync(_brand, CancellationToken))).HidesStorefront);

        await _owner.PostAsync(Confirm).ExpectAsync(HttpStatusCode.NoContent);
        // Repeating it changes nothing.
        await _owner.PostAsync(Confirm).ExpectAsync(HttpStatusCode.NoContent);

        Assert.Equal([IdOf(shown)], await PublishedAsync());
        Assert.Equal(HttpStatusCode.OK, await ImageAsync(shown));
        Assert.Equal([$"brand_user brand {_brand} {_brand} success"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, target_type, target_id, scope_id, outcome)
            FROM audit.records WHERE action = 'brand.activity_confirmed'
            """));
    }

    /// <summary>US-054-AC02 and AC03.</summary>
    [Fact]
    public async Task SigningInOrSomeoneElseDoesNotEndIt()
    {
        await _owner.PassedProductAsync(_operator, _brand);
        const string email = "staff@example.test";
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", BrandRights.StorefrontManage);
        var (_, _, other) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");
        await LastActiveAsync(91);

        var staff = await _api.SignedInAsync(account);
        var owner = await _api.SignedInAsync(_ownerAccount);

        foreach (var browser in (AdminBrowser[])[staff, owner])
            Assert.True((await browser.GetAsync("access")).GetProperty("brand").GetProperty("isInactive").GetBoolean());
        Assert.False((await other.GetAsync("access")).GetProperty("brand").GetProperty("isInactive").GetBoolean());
        await staff.PostAsync(Confirm).ExpectAsync(HttpStatusCode.Forbidden);
        await other.PostAsync(Confirm).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal(HttpStatusCode.Unauthorized,
            await _api.StatusWithTokenAsync(_operator.Token!, "access", Area.Brand));
        Assert.Empty(await PublishedAsync());
        Assert.Empty(await QueryAsync("SELECT id::text FROM audit.records WHERE action = 'brand.activity_confirmed'"));
    }

    /// <summary>US-055-AC03 and AC04. The first request of a day records it once, and operators see it.</summary>
    [Fact]
    public async Task ADayOfActivityIsRecordedOnceAndShownToOperators()
    {
        var unused = await _operator.RegisterBrandAsync("Unused");
        await LastActiveAsync(90);
        await ExecuteAsync("DELETE FROM seller.outbox_messages");

        foreach (var response in await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _owner.RawGetAsync("access"))))
        {
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            response.Dispose();
        }

        var today = Today.ToString("O", CultureInfo.InvariantCulture);
        var due = Today.AddDays(76).ToString("O", CultureInfo.InvariantCulture);
        Assert.Equal([$"seller.brand_inactivity_check.v1 {_brand} {today} warn {due} 00:00:00"], await QueryAsync("""
            SELECT concat_ws(' ', type, aggregate_id, payload->>'activeOn', payload->>'step', next_attempt_at AT TIME ZONE 'Asia/Bangkok')
            FROM seller.outbox_messages
            """));
        Assert.Equal($"{today} False", await ActivityAsync(_brand));
        Assert.Equal(" False", await ActivityAsync(unused));

        await LastActiveAsync(91);
        Assert.Equal($"{Today.AddDays(-91).ToString("O", CultureInfo.InvariantCulture)} True", await ActivityAsync(_brand));
    }

    private async Task<CompleteProduct> PublishedProductAsync()
    {
        var product = await _owner.CompleteProductAsync();
        await _owner.PublishListingAsync(product);
        return product;
    }

    private Task LastActiveAsync(int daysAgo) => ExecuteAsync(string.Create(CultureInfo.InvariantCulture,
        $"UPDATE seller.brands SET last_active_on = '{Today.AddDays(-daysAgo):O}' WHERE id = '{_brand}'"));

    /// <summary>What operators see, which is the same in the list and on the page of the brand.</summary>
    private async Task<string> ActivityAsync(Guid brand)
    {
        var detail = await _operator.GetAsync($"brands/{brand}");
        var listed = (await _operator.GetAsync("brands")).GetProperty("items").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == brand);
        var (first, second) = (Describe(detail), Describe(listed));
        Assert.Equal(first, second);
        return first;

        static string Describe(System.Text.Json.JsonElement item) =>
            $"{item.Text("lastActiveOn")} {item.GetProperty("isInactive").GetBoolean()}";
    }

    private async Task<HttpStatusCode> ImageAsync(CompleteProduct product)
    {
        using var response = await _api.PublicGetAsync($"brands/{_brand}/products/{IdOf(product)}/images/{product.ImageId}");
        return response.StatusCode;
    }

    private async Task<IEnumerable<Guid>> PublishedAsync() =>
        (await AskAsync<IPublishedProducts, IReadOnlyList<PublishedProduct>>(
            products => products.ListAsync(_brand, 0, 10, CancellationToken))).Select(product => product.Id);

    private async Task<TAnswer> AskAsync<TContract, TAnswer>(Func<TContract, Task<TAnswer>> ask) where TContract : notnull
    {
        using var scope = _api.Services.CreateScope();
        return await ask(scope.ServiceProvider.GetRequiredService<TContract>());
    }

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);

    private Task ExecuteAsync(string sql) => DatabaseFixture.ExecuteAsync(Database.Migrator, sql);
}
