using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Content.Domain;

/// <summary>
/// What a brand puts on its storefront. Never delete a block type or a field, because saved versions still hold it.
/// </summary>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed record StorefrontContent(
    [property: JsonRequired] int SchemaVersion,
    [property: JsonRequired] StorefrontTheme Theme,
    [property: JsonRequired] StorefrontBlock[] Blocks)
{
    public const int CurrentSchema = 1;
    public const int MaxBlocks = 12;

    private static readonly string[] SingleTypes = [StorefrontBlock.Hero, StorefrontBlock.Contact];

    /// <summary>The codes are permanent.</summary>
    public static IReadOnlyList<string> Palettes { get; } = ["cream", "stone", "indigo", "straw", "forest"];

    /// <summary>
    /// The codes are permanent. The editor puts the blocks in the order of the template, and the page shows the order
    /// that is stored.
    /// </summary>
    public static IReadOnlyList<string> Templates { get; } = ["products", "story", "gallery"];

    public static JsonSerializerOptions Json { get; } = new(JsonSerializerDefaults.Web);

    /// <summary>What a brand has before its first save.</summary>
    public static StorefrontContent Empty { get; } = new(CurrentSchema, new(Palettes[0]), []);

    /// <summary>Whether it holds something that the earlier routes cannot describe.</summary>
    [JsonIgnore]
    public bool NeedsCurrentFormat => Theme.Template is not null || Blocks.Any(block => block.Hidden is not null);

    /// <summary>The content without the blocks that the brand hides.</summary>
    public StorefrontContent Shown() => this with { Blocks = [.. Blocks.Where(block => block.Hidden is not true)] };

    /// <summary>
    /// Everything that keeps the content from being saved, apart from references that do not exist or belong to another
    /// brand. Unfinished blocks are allowed.
    /// </summary>
    public IEnumerable<Error> Check()
    {
        if (SchemaVersion != CurrentSchema)
            yield return ContentError.BlockInvalid("schemaVersion");
        if (Theme is null || !Palettes.Contains(Theme.Palette))
            yield return Error.Validation("palette_unknown", "Choose one of the palettes.", "theme.palette");
        if (Theme?.Template is { } template && !Templates.Contains(template))
            yield return ContentError.BlockInvalid("theme.template");
        if (Blocks is null)
        {
            yield return ContentError.BlockInvalid("blocks");
            yield break;
        }

        if (Blocks.Length > MaxBlocks)
            yield return ContentError.BlockLimit("blocks", $"Use at most {MaxBlocks} blocks.");
        // A type that is not known is refused below and is never repeated in a message.
        foreach (var type in (Theme?.Template is null ? SingleTypes : StorefrontBlock.Types)
                 .Where(type => Blocks.Count(block => block?.Type == type) > 1))
            yield return ContentError.BlockLimit("blocks", $"Use at most one {type} block.");

        if (Blocks.DistinctBy(block => block?.Id).Count() != Blocks.Length)
            yield return ContentError.BlockInvalid("blocks");
        foreach (var error in Blocks.SelectMany((block, index) =>
                     block?.Check($"blocks[{index}]") ?? [ContentError.BlockInvalid($"blocks[{index}]")]))
        {
            yield return error;
        }
    }

    /// <summary>Every use of an image, with the field that names it.</summary>
    public IEnumerable<(Guid Id, string Field)> ImageUses()
    {
        if (Theme.LogoImageId is { } logo)
            yield return (logo, "theme.logoImageId");
        if (Theme.BannerImageId is { } banner)
            yield return (banner, "theme.bannerImageId");
        for (var index = 0; index < Blocks.Length; index++)
        {
            if (Blocks[index].ImageId is { } image)
                yield return (image, $"blocks[{index}].imageId");
            var images = Blocks[index].Images ?? [];
            for (var position = 0; position < images.Length; position++)
                yield return (images[position].ImageId, $"blocks[{index}].images[{position}].imageId");
        }
    }

    /// <summary>Every product and channel that a block names, in the order of the page.</summary>
    public IEnumerable<StorefrontReference> References() =>
        Blocks.SelectMany((block, index) =>
            (block.ProductIds ?? []).Select((id, position) => new StorefrontReference(
                block.Id, StorefrontReference.Product, id, $"blocks[{index}].productIds[{position}]"))
            .Concat((block.ChannelIds ?? []).Select((id, position) => new StorefrontReference(
                block.Id, StorefrontReference.Channel, id, $"blocks[{index}].channelIds[{position}]"))));

    /// <summary>
    /// SHA-256 over JSON without spaces, with names in ordinal order and without fields that have no value. Saved
    /// versions hold the result, so it must never change. For the same reason the text is written here, because the
    /// characters that the serializer escapes can differ between versions of .NET.
    /// </summary>
    public string Fingerprint()
    {
        var json = new StringBuilder();
        Write(JsonSerializer.SerializeToElement(this, Json), json);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(json.ToString())));
    }

    private static void Write(JsonElement value, StringBuilder json)
    {
        var separator = "";
        if (value.ValueKind == JsonValueKind.Object)
        {
            json.Append('{');
            foreach (var field in value.EnumerateObject().OrderBy(field => field.Name, StringComparer.Ordinal))
            {
                json.Append(separator).Append('"').Append(field.Name).Append("\":");
                Write(field.Value, json);
                separator = ",";
            }

            json.Append('}');
        }
        else if (value.ValueKind == JsonValueKind.Array)
        {
            json.Append('[');
            foreach (var item in value.EnumerateArray())
            {
                json.Append(separator);
                Write(item, json);
                separator = ",";
            }

            json.Append(']');
        }
        else if (value.ValueKind == JsonValueKind.String)
        {
            // The rules allow no other character that JSON must escape.
            json.Append('"').Append(value.GetString()!
                .Replace("\\", @"\\", StringComparison.Ordinal).Replace("\"", "\\\"", StringComparison.Ordinal)
                .Replace("\n", @"\n", StringComparison.Ordinal)).Append('"');
        }
        else
        {
            json.Append(value.GetRawText());
        }
    }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record StorefrontTheme(
    [property: JsonRequired] string Palette,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? LogoImageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? BannerImageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Template = null);

/// <summary>A product or channel in a block. Its own module says whether it qualifies now.</summary>
internal sealed record StorefrontReference(Guid BlockId, string Kind, Guid Id, string Field)
{
    public const string Product = "product";
    public const string Channel = "channel";
}
