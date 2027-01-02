namespace Origin.Modules.Identity.Features.Shared;

/// <summary>The pages to which a provider leads back. They have no host, because the browser is already on the storefront.</summary>
internal static class StorefrontPages
{
    public const string SignedIn = "/sign-in/done";
    public const string Finish = "/sign-in/finish";
    public const string ProviderCancelled = "/sign-in?problem=provider_cancelled";
    public const string ProviderFailed = "/sign-in?problem=provider_failed";
    public const string ProviderTaken = "/account?problem=provider_taken";
}
