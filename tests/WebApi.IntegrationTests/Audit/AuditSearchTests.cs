using System.Net;
using System.Text.Json;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Audit;

public sealed class AuditSearchTests(DatabaseFixture database) : DatabaseTest(database)
{
    [Fact]
    public async Task RecordsArePagedNewestFirstAndEveryReadIsRecorded()
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());
        var expected = await DatabaseFixture.QueryAsync(Database.App, "SELECT id::text FROM audit.records ORDER BY occurred_at DESC, id DESC");

        List<string> read = [];
        string? cursor = null;
        var pages = 0;
        do
        {
            // Later reads add newer records, which a cursor that goes backwards must not return.
            var page = await browser.GetAsync("audit-records?limit=2" + (cursor is null ? "" : $"&cursor={cursor}"));
            read.AddRange(page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetString()!));
            cursor = page.GetProperty("nextCursor").GetString();
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(expected, read);
        Assert.Equal((expected.Count + 1) / 2, pages);
        Assert.Equal([pages.ToString(System.Globalization.CultureInfo.InvariantCulture)], await DatabaseFixture.QueryAsync(
            Database.App, "SELECT count(*)::text FROM audit.records WHERE action = 'audit.read' AND actor_type = 'operator'"));
    }

    [Fact]
    public async Task RecordsCanBeFiltered()
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());

        var added = Items(await browser.GetAsync("audit-records?action=operator.added&outcome=success"));
        var record = Assert.Single(added);
        var target = record.GetProperty("targetId").GetString();
        var at = Uri.EscapeDataString(record.GetProperty("occurredAt").GetString()!);

        Assert.Equal("Ticket 42: synthetic operator", record.GetProperty("reason").GetString());
        Assert.Equal("server_command", record.GetProperty("actorType").GetString());
        Assert.Equal(32, record.GetProperty("traceId").GetString()!.Length);
        Assert.Single(Items(await browser.GetAsync($"audit-records?targetType=operator&targetId={target}&action=operator.added")));
        Assert.Single(Items(await browser.GetAsync("audit-records?actorId=Test%20Admin")));
        Assert.Single(Items(await browser.GetAsync($"audit-records?from={at}&action=operator.added")));
        Assert.Empty(Items(await browser.GetAsync($"audit-records?to={at}&action=operator.added")));
        Assert.Empty(Items(await browser.GetAsync("audit-records?outcome=denied")));
    }

    [Theory]
    [InlineData("limit=0")]
    [InlineData("limit=101")]
    [InlineData("cursor=nonsense")]
    [InlineData("from=yesterday")]
    public async Task AnInvalidSearchIsRefused(string query)
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());

        Assert.Equal(HttpStatusCode.BadRequest, await browser.StatusAsync("audit-records?" + query));
    }

    [Fact]
    public async Task ASignedInAccountWithoutThePermissionIsDeniedAndRecorded()
    {
        await using var api = new AdminApi(Database.App);
        var browser = await api.SignedInAsync(await api.EnrolledAsync());
        await DatabaseFixture.ExecuteAsync(Database.App, "DELETE FROM identity.user_roles");

        using var response = await browser.RawGetAsync("audit-records");
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("permission_denied", await response.Content.ReadAsStringAsync(CancellationToken), StringComparison.Ordinal);
        // An anonymous denial is only counted.
        Assert.Equal(HttpStatusCode.Unauthorized, await api.Browser().StatusAsync("audit-records"));

        Assert.Equal(["endpoint /api/v1/admin/audit-records denied"], await DatabaseFixture.QueryAsync(Database.App,
            "SELECT concat_ws(' ', target_type, target_id, outcome) FROM audit.records WHERE action = 'access.denied'"));
    }

    private static List<JsonElement> Items(JsonElement page) => [.. page.GetProperty("items").EnumerateArray()];
}
