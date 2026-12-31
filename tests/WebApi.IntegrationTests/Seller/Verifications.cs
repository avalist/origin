using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Origin.WebApi.IntegrationTests.Common;
using Origin.WebApi.IntegrationTests.Identity;
using Origin.WebApi.IntegrationTests.Operations;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>Synthetic verifications, filled in as the brand portal does it.</summary>
internal static class Verifications
{
    public const string Draft = "verification/draft";
    public const string Pdf = "application/pdf";
    public const string ChannelAddress = "https://shop.example.com/";

    /// <summary>An API that can use the file storage.</summary>
    public static AdminApi ApiWithFiles(
        this TestDatabase database, DatabaseFixture server, TestClock? clock = null, Action<IWebHostBuilder>? configure = null) =>
        new(database.App, clock, builder =>
        {
            foreach (var (key, value) in server.FileSettings)
                builder.UseSetting(key, value);
            configure?.Invoke(builder);
        });

    /// <summary>A brand that may be onboarded, with an owner who is signed in.</summary>
    public static async Task<(Guid Brand, Operator Account, AdminBrowser Owner)> BrandWithOwnerAsync(
        this AdminApi api, TestDatabase database, AdminBrowser administrator, string email)
    {
        var brand = await administrator.RegisterBrandAsync();
        await administrator.ApproveAsync("brand_onboarding", brandId: brand);
        var account = await api.EnrolledAsync(email, Area.Brand);
        await database.JoinBrandAsync(brand, email, "owner");
        return (brand, account, await api.SignedInAsync(account));
    }

    public static Dictionary<string, object?> Details() => new()
    {
        ["sellerType"] = "company", ["legalName"] = "Synthetic Coffee Co., Ltd.", ["registrationNumber"] = "0100000000001",
        ["categories"] = (string[])["coffee", "tea"], ["roles"] = (string[])["maker"],
        ["addressLine"] = "1 Synthetic Road", ["subdistrict"] = "Subdistrict", ["district"] = "District",
        ["province"] = "Province", ["postalCode"] = "10000", ["fullAddressIsPublic"] = false,
        ["contactName"] = "Synthetic Contact", ["contactEmail"] = "contact@example.test", ["contactPhone"] = "02 000 0000",
        ["publicName"] = "Synthetic Coffee", ["publicEmail"] = null, ["publicPhone"] = null
    };

    /// <summary>A small but complete PDF. The text makes it recognizable.</summary>
    public static byte[] PdfWith(string text)
    {
        var start = $"%PDF-1.4\n%{text}\n";
        return Encoding.ASCII.GetBytes($"{start}xref\nstartxref\n{start.Length}\n%%EOF\n");
    }

    public static async Task<HttpResponseMessage> UploadAsync(
        this AdminBrowser browser, string type, byte[] file, string contentType = Pdf)
    {
        using var content = new ByteArrayContent(file);
        content.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return await browser.PostAsync($"{Draft}/files?type={type}", content);
    }

    public static async Task<Guid> UploadedAsync(this AdminBrowser browser, string type, string text = "Synthetic")
    {
        using var response = await browser.UploadAsync(type, PdfWith(text));
        return (await response.ExpectAsync(HttpStatusCode.OK)).GetProperty("id").GetGuid();
    }

    public static async Task<JsonElement> ExpectAsync(this HttpResponseMessage response, HttpStatusCode expected)
    {
        var text = await response.Content.ReadAsStringAsync(TestContext.Current.CancellationToken);
        Assert.True(response.StatusCode == expected, $"{(int)response.StatusCode} {text}");
        return text.Length == 0 ? default : JsonElement.Parse(text);
    }

    public static async Task ExpectAsync(this Task<HttpResponseMessage> sending, HttpStatusCode expected, string? code = null)
    {
        using var response = await sending;
        var body = await response.ExpectAsync(expected);
        if (code is not null)
            Assert.Equal(code, body.Text("code"));
    }

    public static async Task<JsonElement> InProgressAsync(this AdminBrowser browser) =>
        (await browser.GetAsync("verification")).GetProperty("inProgress");

    public static async Task<int> DraftVersionAsync(this AdminBrowser browser) =>
        (await browser.InProgressAsync()).GetProperty("version").GetInt32();

    public static async Task<HttpResponseMessage> SaveDetailsAsync(
        this AdminBrowser browser, IReadOnlyDictionary<string, object?> details, int? version = null) =>
        await browser.PutAsync(Draft, new { version = version ?? await browser.DraftVersionAsync(), details });

    /// <summary>Gives every file of the draft this last valid day, or says that none expires.</summary>
    public static async Task<HttpResponseMessage> SaveDocumentsAsync(
        this AdminBrowser browser, DateOnly? expiresOn = null, string? noFoodPermitReason = "Sells whole beans only")
    {
        var draft = await browser.InProgressAsync();
        return await browser.PutAsync($"{Draft}/documents", new
        {
            version = draft.GetProperty("version").GetInt32(),
            documents = draft.GetProperty("documents").EnumerateArray().Select(document => new
            {
                fileId = document.GetProperty("fileId").GetGuid(), expiresOn, neverExpires = expiresOn is null
            }),
            noFoodPermitReason, contentRightsConfirmed = true
        });
    }

    public static async Task AcceptAgreementAsync(this AdminBrowser browser)
    {
        var shown = await browser.GetAsync("agreement");
        await browser.ExpectAsync(HttpStatusCode.NoContent, "agreement/accept",
            new { version = shown.GetProperty("version").GetInt32(), fingerprint = shown.Text("fingerprint") });
    }

    /// <summary>Accepts the agreement and fills in a draft that can be submitted. Returns its two files.</summary>
    public static async Task<(Guid Identity, Guid Premises)> CompleteDraftAsync(this AdminBrowser browser)
    {
        await browser.AcceptAgreementAsync();
        await browser.ExpectAsync(HttpStatusCode.NoContent, Draft);
        await browser.SaveDetailsAsync(Details()).ExpectAsync(HttpStatusCode.NoContent);
        var files = (await browser.UploadedAsync("identity"), await browser.UploadedAsync("premises"));
        await browser.SaveDocumentsAsync().ExpectAsync(HttpStatusCode.NoContent);
        return files;
    }

    public static async Task<HttpResponseMessage> SubmitAsync(this AdminBrowser browser) =>
        await browser.PostAsync($"{Draft}/submit", new { version = await browser.DraftVersionAsync() });

    /// <summary>Adds a channel. It is live, unless a rule puts it into review.</summary>
    public static async Task<Guid> AddChannelAsync(this AdminBrowser owner, string address = ChannelAddress) =>
        (await owner.ExpectAsync(HttpStatusCode.OK, "channels", new { type = "website", address })).GetProperty("id").GetGuid();

    /// <summary>What an operator sees of a channel.</summary>
    public static async Task<JsonElement> ChannelAsync(this AdminBrowser administrator, Guid brand, Guid channel) =>
        (await administrator.GetAsync($"brands/{brand}/verification")).GetProperty("channels").EnumerateArray()
            .Single(item => item.GetProperty("id").GetGuid() == channel);

    /// <summary>Puts the channel into review, as the admin portal does it.</summary>
    public static async Task<HttpResponseMessage> ReviewChannelAsync(
        this AdminBrowser administrator, Guid brand, Guid channel, string reason) =>
        await administrator.PostAsync($"brands/{brand}/channels/{channel}/review",
            new { version = (await administrator.ChannelAsync(brand, channel)).GetProperty("version").GetInt32(), reason });

    /// <summary>Decides the channel, as the admin portal does it.</summary>
    public static async Task<HttpResponseMessage> DecideChannelAsync(
        this AdminBrowser administrator, Guid brand, Guid channel, string decision, string? reason = null) =>
        await administrator.PostAsync($"brands/{brand}/channels/{channel}/decide",
            new { version = (await administrator.ChannelAsync(brand, channel)).GetProperty("version").GetInt32(), decision, reason });

    /// <summary>What an operator sees of the brand's newest submitted version.</summary>
    public static async Task<JsonElement> LatestSubmissionAsync(this AdminBrowser administrator, Guid brand) =>
        (await administrator.GetAsync($"brands/{brand}/verification")).GetProperty("submissions")[0];

    /// <summary>Decides the newest submitted version, as the admin portal does it.</summary>
    public static async Task<HttpResponseMessage> DecideAsync(
        this AdminBrowser administrator, Guid brand, string decision, string? reason = null, DateOnly? endsOn = null)
    {
        var submission = await administrator.LatestSubmissionAsync(brand);
        return await administrator.PostAsync($"brands/{brand}/verification/submissions/{submission.Text("id")}/decide",
            new { version = submission.GetProperty("version").GetInt32(), decision, reason, endsOn });
    }
}
