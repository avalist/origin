using System.Text.RegularExpressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Seller.Domain;

/// <summary>
/// The rules for the address of a channel. The server never opens one. People do, so it must show plainly where it
/// leads.
/// </summary>
internal static partial class ChannelAddress
{
    private const string Scheme = "https://";

    /// <summary>These types take only their own hosts and the names below them. The others take any public host.</summary>
    private static readonly Dictionary<string, string> Hosts = new(StringComparer.Ordinal)
    {
        ["facebook"] = "facebook.com", ["instagram"] = "instagram.com", ["line"] = "line.me", ["tiktok"] = "tiktok.com",
        ["shopee"] = "shopee.co.th", ["lazada"] = "lazada.co.th"
    };

    /// <summary>Names that never lead to a public site.</summary>
    private static readonly string[] PrivateEndings =
        ["alt", "arpa", "example", "internal", "invalid", "lan", "local", "localhost", "onion", "test"];

    /// <summary>
    /// The form that is stored, shown and compared: the host in small letters, with other scripts in their ASCII form,
    /// and no fragment.
    /// </summary>
    public static Result<string> Normalize(string type, string? address)
    {
        var text = address?.Trim() ?? "";
        // Browsers read a backslash as a slash, so it could hide the real host.
        if (!text.StartsWith(Scheme, StringComparison.OrdinalIgnoreCase)
            || text.Any(character => character == '\\' || char.IsControl(character) || char.IsWhiteSpace(character)))
            return ChannelError.AddressInvalid();

        // Read from the text, because a parsed address no longer shows an empty user name or the usual port.
        var authority = text[Scheme.Length..].Split('/', '?', '#')[0];
        if (authority.Contains('@', StringComparison.Ordinal) || authority.Contains(':', StringComparison.Ordinal)
            || !Uri.TryCreate(text, UriKind.Absolute, out var uri) || uri.HostNameType != UriHostNameType.Dns)
            return ChannelError.AddressInvalid();

        var host = uri.IdnHost.ToLowerInvariant();
        var normalized = $"{Scheme}{host}{uri.AbsolutePath}{uri.Query}";
        return IsPublic(host) && FitsType(type, host) && normalized.Length <= Channel.AddressLength
            ? normalized
            : ChannelError.AddressInvalid();
    }

    private static bool IsPublic(string host) =>
        host.Length <= 253 && HostName().IsMatch(host)
        && !PrivateEndings.Contains(host[(host.LastIndexOf('.') + 1)..], StringComparer.Ordinal);

    private static bool FitsType(string type, string host) =>
        !Hosts.TryGetValue(type, out var own) || host == own || host.EndsWith($".{own}", StringComparison.Ordinal);

    /// <summary>At least two parts, the last of which starts with a letter, so that no number passes as a name.</summary>
    [GeneratedRegex(@"\A([a-z0-9]([a-z0-9-]{0,61}[a-z0-9])?\.)+[a-z]([a-z0-9-]{0,61}[a-z0-9])\z", RegexOptions.CultureInvariant)]
    private static partial Regex HostName();
}
