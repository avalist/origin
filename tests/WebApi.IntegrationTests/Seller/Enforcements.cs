using System.Net;
using Origin.WebApi.IntegrationTests.Identity;

namespace Origin.WebApi.IntegrationTests.Seller;

/// <summary>Actions of operators, taken and lifted as the admin portal does it.</summary>
internal static class Enforcements
{
    public const string Reason = "Synthetic reason for the owner";
    public const string Note = "Synthetic evidence for operators";
    public const string LiftReason = "Synthetic reason to show it again";

    public static string PathOf(Guid brand) => $"brands/{brand}/enforcement";

    public static object Body(string kind, string target, Guid? productId = null) =>
        new { kind, target, productId, reason = Reason, note = Note };

    public static async Task<Guid> EnforceAsync(
        this AdminBrowser administrator, Guid brand, string kind, string target, Guid? productId = null) =>
        (await administrator.ExpectAsync(HttpStatusCode.Created, PathOf(brand), Body(kind, target, productId)))
            .GetProperty("id").GetGuid();

    public static Task<HttpResponseMessage> LiftAsync(this AdminBrowser administrator, Guid brand, Guid action) =>
        administrator.PostAsync($"{PathOf(brand)}/{action}/lift", new { reason = LiftReason });
}
