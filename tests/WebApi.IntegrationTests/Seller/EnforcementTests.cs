using System.Net;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Origin.BuildingBlocks.Brands;
using Origin.BuildingBlocks.Security;
using Origin.WebApi.IntegrationTests.Catalogue;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;
using static Origin.WebApi.IntegrationTests.Content.StorefrontPublicationTests;
using static Origin.WebApi.IntegrationTests.Content.StorefrontTests;
using static Origin.WebApi.IntegrationTests.Seller.Enforcements;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>US-032 to US-035 and TF-12: what operators hide, for every module, until they show it again.</summary>
public sealed class EnforcementTests(DatabaseFixture server) : DatabaseTest(server), IAsyncLifetime
{
    private readonly DatabaseFixture _server = server;
    private AdminApi _api = null!;
    private Operator _operatorAccount = null!;
    private AdminBrowser _operator = null!;
    private AdminBrowser _owner = null!;
    private Guid _brand;

    private string Path => PathOf(_brand);

    async ValueTask IAsyncLifetime.InitializeAsync()
    {
        await InitializeAsync();
        _api = Database.ApiWithFiles(_server);
        _operatorAccount = await _api.EnrolledAsync();
        _operator = await _api.SignedInAsync(_operatorAccount);
        (_brand, _, _owner) = await _api.ApprovedSellerAsync(Database, _operator);
    }

    async ValueTask IAsyncDisposable.DisposeAsync()
    {
        await _api.DisposeAsync();
        await DisposeAsync();
    }

    /// <summary>US-032-AC01 and AC02, and TF-12-TC01.</summary>
    [Fact]
    public async Task ASuspendedBrandIsGoneAtOnceAndCannotBringItselfBack()
    {
        var (product, _) = await _owner.PassedProductAsync(_operator, _brand);
        await _owner.AddChannelAsync();
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        await SaveAsync(_owner, 0, Content.StorefrontTests.Content("forest", Announcement()));
        Assert.Single((await VerifiedAsync())!.Facts.Channels);
        Assert.Single(await PublishedAsync());

        // A pause never keeps anything visible.
        await _operator.PauseAsync("brand_onboarding", _brand);
        var action = await _operator.EnforceAsync(_brand, "restriction", "brand");
        await _operator.ReopenAsync("brand_onboarding", 2, _brand);

        Assert.Null(await VerifiedAsync());
        Assert.Empty(await PublishedAsync());
        Assert.Equal([$"operator {_operatorAccount.Email} enforcement_action {action} {_brand} restriction brand"], await QueryAsync("""
            SELECT concat_ws(' ', actor_type, email, target_type, target_id, scope_id, changes->'kind'->>'to', changes->'target'->>'to')
            FROM audit.records JOIN identity.users ON users.id::text = actor_id WHERE action = 'enforcement.recorded'
            """));
        Assert.Empty(await QueryAsync($"SELECT 'found' FROM audit.records r WHERE r::text LIKE '%{Reason}%' OR r::text LIKE '%{Note}%'"));

        await _owner.ExpectAsync(HttpStatusCode.NoContent, Verifications.Draft);
        await _owner.SubmitAsync().ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideAsync(_brand, "approved").ExpectAsync(HttpStatusCode.NoContent);

        Assert.Null(await VerifiedAsync());
        await _owner.PostAsync(product.Path + "/publish", new { version = product.Version })
            .ExpectAsync(HttpStatusCode.Forbidden, "product_scope_denied");
        await _owner.PostAsync(Publications, new { version = 1 }).ExpectAsync(HttpStatusCode.Forbidden, "storefront_scope_denied");
        await _owner.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
    }

    /// <summary>US-032-AC03 and AC04.</summary>
    [Fact]
    public async Task LiftingOneActionLeavesTheOthersInForce()
    {
        var (hidden, _) = await _owner.PassedProductAsync(_operator, _brand);
        var shown = await _owner.CompleteProductAsync();
        await _owner.PublishListingAsync(shown);
        await _operator.EnforceAsync(_brand, "restriction", "product", IdOf(hidden));
        var suspension = await _operator.EnforceAsync(_brand, "restriction", "brand");

        await _operator.LiftAsync(_brand, suspension).ExpectAsync(HttpStatusCode.NoContent);

        Assert.NotNull(await VerifiedAsync());
        Assert.Equal([IdOf(shown)], await PublishedAsync());

        suspension = await _operator.EnforceAsync(_brand, "restriction", "brand");
        var termination = await _operator.EnforceAsync(_brand, "termination", "brand");
        await _operator.LiftAsync(_brand, suspension).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Null(await VerifiedAsync());

        // An appeal may succeed.
        await _operator.LiftAsync(_brand, termination).ExpectAsync(HttpStatusCode.NoContent);
        Assert.NotNull(await VerifiedAsync());
        await _operator.LiftAsync(_brand, termination).ExpectAsync(HttpStatusCode.Conflict, "enforcement_ended");
        Assert.Equal(["3"], await QueryAsync("SELECT count(*)::text FROM audit.records WHERE action = 'enforcement.lifted'"));
    }

    /// <summary>US-033-AC01 and AC02.</summary>
    [Fact]
    public async Task AHiddenProductStaysHiddenWhateverTheBrandAndAReviewDo()
    {
        var (product, revision) = await _owner.PassedProductAsync(_operator, _brand);
        var other = await _owner.CompleteProductAsync();
        await _owner.PublishListingAsync(other);
        Assert.False(await IsRestrictedAsync(product.Path));

        await _operator.EnforceAsync(_brand, "restriction", "product", IdOf(product));

        Assert.Equal([IdOf(other)], await PublishedAsync());
        Assert.True(await IsRestrictedAsync(product.Path));
        Assert.False(await IsRestrictedAsync(other.Path));
        // Neither the choices of the storefront nor the cover know it any more.
        Assert.Equal([IdOf(other)], (await _owner.GetAsync("storefront/products")).EnumerateArray()
            .Select(row => row.GetProperty("id").GetGuid()));
        await _owner.RawGetAsync($"storefront/products/{IdOf(product)}/cover").ExpectAsync(HttpStatusCode.NotFound, "image_unknown");

        await _operator.ReviewListingAsync(Listings.ReviewPath(_brand, product), revision, 2, Reason).ExpectAsync(HttpStatusCode.NoContent);
        await _operator.DecideListingAsync(Listings.ReviewPath(_brand, product), revision, "passed", version: 3)
            .ExpectAsync(HttpStatusCode.NoContent);
        Assert.Equal([IdOf(other)], await PublishedAsync());

        var edited = await _owner.PutAsync(product.Path, product.Edit with { Title = "ชาใหม่" });
        Assert.True((await edited.ExpectAsync(HttpStatusCode.OK)).GetProperty("isRestricted").GetBoolean());
        await _owner.PostAsync(product.Path + "/unpublish").ExpectAsync(HttpStatusCode.NoContent);
        await _owner.PostAsync(product.Path + "/publish", new { version = product.Version + 1 }).ExpectAsync(HttpStatusCode.Created);
        Assert.Equal([IdOf(other)], await PublishedAsync());
        edited.Dispose();
    }

    /// <summary>US-033-AC03.</summary>
    [Fact]
    public async Task OnlyAProductThatThisBrandPublishedCanBeATarget()
    {
        var draft = await _owner.CompleteProductAsync();
        var (otherBrand, _, otherOwner) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        var (foreign, _) = await otherOwner.PassedProductAsync(_operator, otherBrand);

        foreach (var product in (Guid[])[IdOf(draft), IdOf(foreign), Guid.CreateVersion7()])
            await _operator.RefusedAsync(HttpStatusCode.NotFound, "product_unknown", Path, Body("warning", "product", product));
        await _operator.RefusedAsync(HttpStatusCode.NotFound, "brand_unknown", PathOf(Guid.CreateVersion7()), Body("warning", "brand"));
        await _operator.RawGetAsync(PathOf(Guid.CreateVersion7())).ExpectAsync(HttpStatusCode.NotFound, "brand_unknown");
        await _operator.RefusedAsync(HttpStatusCode.BadRequest, "validation_failed", Path, Body("termination", "storefront"));
        await _operator.PostAsync(Path, new { kind = "warning", target = "brand", reason = Reason, note = Note, until = "2027-01-01" })
            .ExpectAsync(HttpStatusCode.BadRequest);

        Assert.Empty(await QueryAsync("SELECT id::text FROM seller.enforcement_actions"));

        // An action is found only through its own brand.
        var action = await _operator.EnforceAsync(otherBrand, "restriction", "product", IdOf(foreign));
        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NotFound, "enforcement_unknown");
    }

    /// <summary>US-034-AC01 without images.</summary>
    [Fact]
    public async Task AHiddenStorefrontLeavesTheProductsAndCanStillBeEdited()
    {
        var (product, _) = await _owner.PassedProductAsync(_operator, _brand);
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        Assert.False((await SaveAsync(_owner, 0, Content.StorefrontTests.Content("forest", Announcement())))
            .GetProperty("isRestricted").GetBoolean());

        var action = await _operator.EnforceAsync(_brand, "restriction", "storefront");

        Assert.True((await RestrictionsAsync()).HidesStorefront);
        Assert.Equal([IdOf(product)], await PublishedAsync());
        Assert.True((await SaveAsync(_owner, 1, Content.StorefrontTests.Content("stone", Announcement())))
            .GetProperty("isRestricted").GetBoolean());
        await RequestAsync(_owner, 2);
        Assert.True(await IsRestrictedAsync("storefront/draft"));

        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
        Assert.False((await RestrictionsAsync()).HidesStorefront);
        Assert.False(await IsRestrictedAsync("storefront/draft"));
    }

    /// <summary>US-058-AC04, apart from the feed.</summary>
    [Fact]
    public async Task AHiddenUpdateStaysHiddenAfterAnEditUntilItIsLifted()
    {
        await _operator.ApproveAsync("public_publishing", brandId: _brand);
        var (hidden, other) = (await WriteAsync(_owner, "ข้อความแรก"), await WriteAsync(_owner, "อีกข่าว"));
        await _operator.EnforceAsync(_brand, "warning", "update", updateId: hidden);
        Assert.Empty(await HiddenUpdatesAsync());

        var action = await _operator.EnforceAsync(_brand, "restriction", "update", updateId: hidden);
        await _operator.RefusedAsync(HttpStatusCode.Conflict, "enforcement_exists", Path, Body("restriction", "update", null, hidden));
        Assert.Equal([hidden], await HiddenUpdatesAsync());

        await _owner.PutAsync($"updates/{hidden}", new { version = 1, text = "ข้อความใหม่" }).ExpectAsync(HttpStatusCode.OK);
        Assert.Equal([hidden], await HiddenUpdatesAsync());
        foreach (var (browser, path) in new[] { (_owner, "updates"), (_operator, $"brands/{_brand}/updates") })
        {
            Assert.Equal([(other, "อีกข่าว", false), (hidden, "ข้อความใหม่", true)],
                (await browser.GetAsync(path)).GetProperty("items").EnumerateArray()
                    .Select(item => (item.GetProperty("id").GetGuid(), item.Text("text")!, item.GetProperty("isHidden").GetBoolean()))
                    .OrderBy(item => item.Item3));
        }

        // The owner reads what it was about, and why.
        Assert.All((await _owner.GetAsync("enforcement")).EnumerateArray(), item => Assert.Equal(
            ("update", hidden.ToString(), "ข้อความแรก", Reason),
            (item.Text("target"), item.Text("updateId"), item.Text("updateText"), item.Text("reason"))));

        await _operator.LiftAsync(_brand, action).ExpectAsync(HttpStatusCode.NoContent);
        Assert.Empty(await HiddenUpdatesAsync());

        var (foreignBrand, _, foreignOwner) = await _api.ApprovedSellerAsync(Database, _operator, "other@example.test");
        await _operator.ApproveAsync("public_publishing", brandId: foreignBrand);
        var foreign = await WriteAsync(foreignOwner, "ของแบรนด์อื่น");
        await _owner.DeleteAsync($"updates/{other}").ExpectAsync(HttpStatusCode.NoContent);
        foreach (var unknown in (Guid[])[other, foreign, Guid.CreateVersion7()])
            await _operator.RefusedAsync(HttpStatusCode.NotFound, "update_unknown", Path, Body("warning", "update", null, unknown));

        static async Task<Guid> WriteAsync(AdminBrowser owner, string text) =>
            (await owner.ExpectAsync(HttpStatusCode.Created, "updates", new { text })).GetProperty("id").GetGuid();

        // Both contracts must say the same.
        async Task<IReadOnlySet<Guid>> HiddenUpdatesAsync()
        {
            var hiddenUpdates = (await RestrictionsAsync()).HiddenUpdates;
            var listed = Assert.Single(await AskAsync<IDiscoverableBrands, IReadOnlyList<DiscoverableBrand>>(
                brands => brands.ListAsync(CancellationToken)), brand => brand.Id == _brand);
            Assert.Equal(hiddenUpdates, listed.HiddenUpdates);
            return hiddenUpdates;
        }
    }

    /// <summary>US-035-AC01 and AC02, and TF-12-TC04.</summary>
    [Fact]
    public async Task TheOwnerSeesEveryActionWithoutTheNoteAndWhoActed()
    {
        var (product, _) = await _owner.PassedProductAsync(_operator, _brand);
        var warning = await _operator.EnforceAsync(_brand, "warning", "product", IdOf(product));
        Assert.Equal([IdOf(product)], await PublishedAsync());
        await _operator.LiftAsync(_brand, warning).ExpectAsync(HttpStatusCode.Conflict, "enforcement_ended");
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await _operator.EnforceAsync(_brand, "warning", "product", IdOf(product));
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        var lifted = await _operator.EnforceAsync(_brand, "restriction", "brand");
        await _operator.LiftAsync(_brand, lifted).ExpectAsync(HttpStatusCode.NoContent);
        _api.Clock.Advance(TimeSpan.FromMinutes(1));
        await _operator.EnforceAsync(_brand, "restriction", "storefront");
        string[] expected =
        [
            "restriction storefront   active", $"restriction brand   {LiftReason}",
            $"warning product {IdOf(product)} ชาตัวอย่าง active", $"warning product {IdOf(product)} ชาตัวอย่าง active"
        ];

        var all = await _operator.GetAsync(Path);
        Assert.Equal(expected, all.EnumerateArray().Select(Describe));
        Assert.All(all.EnumerateArray(), item => Assert.Equal(Note, item.Text("note")));
        Assert.NotNull(all[1].Text("liftedBy"));

        using var response = await _owner.RawGetAsync("enforcement");
        var own = await response.ExpectAsync(HttpStatusCode.OK);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal(expected, own.EnumerateArray().Select(Describe));
        Assert.All(own.EnumerateArray(), item => Assert.Equal(
            ["createdAt", "id", "kind", "liftReason", "liftedAt", "productId", "productTitle", "reason", "target", "updateId", "updateText"],
            item.EnumerateObject().Select(field => field.Name).Order(StringComparer.Ordinal)));

        static string Describe(JsonElement item) => string.Join(' ', item.Text("kind"), item.Text("target"),
            item.Text("productId"), item.Text("productTitle"), item.Text("liftReason") ?? "active");
    }

    /// <summary>US-032-AC05 and US-035-AC03.</summary>
    [Fact]
    public async Task OnlyOperatorsActAndOnlyTheOwnerReadsTheirOwnHistory()
    {
        var action = await _operator.EnforceAsync(_brand, "restriction", "storefront");
        const string email = "staff@example.test";
        var account = await _api.EnrolledAsync(email, Area.Brand);
        await Database.JoinBrandAsync(_brand, email, "staff", BrandRights.StorefrontManage);
        var staff = await _api.SignedInAsync(account);
        var (_, _, other) = await _api.BrandWithOwnerAsync(Database, _operator, "other@example.test");

        Assert.Equal(HttpStatusCode.Forbidden, await staff.StatusAsync("enforcement"));
        Assert.True(await IsRestrictedAsync("storefront/draft", staff));
        Assert.Empty((await other.GetAsync("enforcement")).EnumerateArray());
        Assert.Equal(HttpStatusCode.Unauthorized, await _api.StatusWithTokenAsync(_owner.Token!, Path, Area.Admin, Area.Admin));
        var stranger = _api.Browser();
        await stranger.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", Path, Body("restriction", "brand"));
        await stranger.RefusedAsync(HttpStatusCode.Unauthorized, "authentication_required", $"{Path}/{action}/lift", new { reason = Reason });
        Assert.True((await RestrictionsAsync()).HidesStorefront);
    }

    /// <summary>TF-12-TC03.</summary>
    [Theory]
    [InlineData("brand")]
    [InlineData("product")]
    public async Task OfTwoOperatorsAtOnceOnlyOneTakesTheSameAction(string target)
    {
        Guid? product = target == "product" ? IdOf((await _owner.PassedProductAsync(_operator, _brand)).Product) : null;
        var second = await _api.SignedInAsync(await _api.EnrolledAsync("second@example.test"));
        var body = Body("restriction", target, product);

        var answers = await Task.WhenAll(_operator.PostAsync(Path, body), second.PostAsync(Path, body));

        Assert.Equal([HttpStatusCode.Created, HttpStatusCode.Conflict], answers.Select(answer => answer.StatusCode).Order());
        var refused = await answers.Single(answer => answer.StatusCode == HttpStatusCode.Conflict).ExpectAsync(HttpStatusCode.Conflict);
        Assert.Equal("enforcement_exists", refused.Text("code"));
        foreach (var answer in answers)
            answer.Dispose();

        // The database refuses it too, also without a product, and the login of the API cannot rewrite the history.
        await RefusedAsync(PostgresErrorCodes.UniqueViolation, """
            INSERT INTO seller.enforcement_actions (id, brand_id, kind, target, product_id, product_title, reason, note, created_by, created_at)
            SELECT gen_random_uuid(), brand_id, kind, target, product_id, product_title, reason, note, created_by, created_at
            FROM seller.enforcement_actions
            """);
        await RefusedAsync(PostgresErrorCodes.InsufficientPrivilege, "UPDATE seller.enforcement_actions SET reason = 'Another reason'");
        await RefusedAsync(PostgresErrorCodes.InsufficientPrivilege, "DELETE FROM seller.enforcement_actions");
    }

    private async Task RefusedAsync(string state, string sql) =>
        Assert.Equal(state, (await Assert.ThrowsAsync<PostgresException>(() => DatabaseFixture.ExecuteAsync(Database.App, sql))).SqlState);

    private async Task<bool> IsRestrictedAsync(string path, AdminBrowser? browser = null) =>
        (await (browser ?? _owner).GetAsync(path)).GetProperty("isRestricted").GetBoolean();

    // The answers that other modules get.

    private Task<VerifiedBrand?> VerifiedAsync() =>
        AskAsync<IVerifiedBrands, VerifiedBrand?>(brands => brands.FindAsync(_brand, CancellationToken));

    private async Task<IEnumerable<Guid>> PublishedAsync() =>
        (await AskAsync<IPublishedProducts, IReadOnlyList<PublishedProduct>>(
            products => products.ListAsync(_brand, 0, 10, CancellationToken))).Select(product => product.Id);

    private Task<BrandRestrictions> RestrictionsAsync() =>
        AskAsync<IRestrictions, BrandRestrictions>(restrictions => restrictions.FindAsync(_brand, CancellationToken));

    private async Task<TAnswer> AskAsync<TContract, TAnswer>(Func<TContract, Task<TAnswer>> ask) where TContract : notnull
    {
        using var scope = _api.Services.CreateScope();
        return await ask(scope.ServiceProvider.GetRequiredService<TContract>());
    }

    private static Guid IdOf(CompleteProduct product) => Guid.Parse(product.Path["products/".Length..]);

    private Task<IReadOnlyList<string>> QueryAsync(string sql) => DatabaseFixture.QueryAsync(Database.App, sql);
}
