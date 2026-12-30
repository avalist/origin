using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Content.Domain;

/// <summary>
/// One block of any type. <see cref="Check"/> refuses the fields that its type does not have. Unfinished work can be
/// saved, so what a block still lacks is told by <see cref="IsComplete"/> instead.
/// </summary>
/// <param name="Hidden">True or left out, so that a shown block has one form and one fingerprint.</param>
[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
[JsonNumberHandling(JsonNumberHandling.Strict)]
internal sealed partial record StorefrontBlock(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired] string Type,
    [property: JsonRequired] int SchemaVersion,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Heading = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? Text = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid? ImageId = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string? ImageAlt = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GalleryImage[]? Images = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid[]? ProductIds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid[]? ChannelIds = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] bool? Hidden = null)
{
    public const string Hero = "hero";
    public const string Story = "story";
    public const string Gallery = "gallery";
    public const string Products = "products";
    public const string Announcement = "announcement";
    public const string Contact = "contact";

    public static IReadOnlyList<string> Types { get; } = [Hero, Story, Gallery, Products, Announcement, Contact];

    private const int HeadingLength = 80;
    private const int AltLength = 150;

    /// <summary>Whether customers could see this block. Ask only about content that <see cref="Check"/> accepts.</summary>
    public bool IsComplete() => Type switch
    {
        Hero => Heading is not null,
        Story => Heading is not null && Text is not null && (ImageId is null || ImageAlt is not null),
        Gallery => Images is { Length: >= 2 } && Images.All(image => image.Alt.Length > 0),
        Products => ProductIds is not null,
        Announcement => Text is not null,
        Contact => ChannelIds is not null,
        _ => false
    };

    public IEnumerable<Error> Check(string path)
    {
        string[]? fields = Type switch
        {
            Hero => ["heading", "text"],
            Story => ["heading", "text", "imageId", "imageAlt", "hidden"],
            Gallery => ["heading", "images", "hidden"],
            Products => ["heading", "productIds", "hidden"],
            Announcement => ["text", "hidden"],
            Contact => ["heading", "channelIds", "hidden"],
            _ => null
        };
        if (fields is null)
            return [ContentError.BlockInvalid($"{path}.type")];

        var errors = new List<Error?>();
        if (SchemaVersion != StorefrontContent.CurrentSchema)
            errors.Add(ContentError.BlockInvalid($"{path}.schemaVersion"));
        (string Name, object? Value)[] sent =
        [
            ("heading", Heading), ("text", Text), ("imageId", ImageId), ("imageAlt", ImageAlt), ("images", Images),
            ("productIds", ProductIds), ("channelIds", ChannelIds), ("hidden", Hidden)
        ];
        var foreign = sent.Where(field => field.Value is not null && !fields.Contains(field.Name)).ToList();
        if (foreign.Count > 0)
            return [.. errors.OfType<Error>(), .. foreign.Select(field => ContentError.BlockInvalid($"{path}.{field.Name}"))];

        if (Hidden is false)
            errors.Add(ContentError.BlockInvalid($"{path}.hidden"));
        errors.Add(CheckText(Heading, $"{path}.heading", HeadingLength));
        switch (Type)
        {
            case Hero:
                errors.Add(CheckText(Text, $"{path}.text", 300, lines: true));
                break;
            case Story:
                errors.Add(CheckText(Text, $"{path}.text", 3000, lines: true));
                // The text describes the image, so it cannot be there alone.
                errors.Add(ImageId is null && ImageAlt is not null
                    ? ContentError.BlockInvalid($"{path}.imageAlt")
                    : CheckText(ImageAlt, $"{path}.imageAlt", AltLength));
                break;
            case Announcement:
                errors.Add(CheckText(Text, $"{path}.text", 200, lines: true));
                break;
            case Gallery:
                errors.Add(CheckList(Images?.Select(image => image?.ImageId), $"{path}.images", 8));
                errors.AddRange((Images ?? []).Select((image, index) => CheckImage(image, $"{path}.images[{index}]")));
                break;
            case Products:
                errors.Add(CheckList(ProductIds, $"{path}.productIds", 12));
                break;
            default:
                errors.Add(CheckList(ChannelIds, $"{path}.channelIds", 8));
                break;
        }

        return errors.OfType<Error>();
    }

    private static Error? CheckImage(GalleryImage? image, string path)
    {
        if (image is null)
            return ContentError.BlockInvalid(path);
        // An image that is not described yet has an empty text, because the field is required.
        return image.Alt is "" ? null : CheckRequiredText(image.Alt, $"{path}.alt", AltLength);
    }

    /// <summary>Nothing chosen is a missing list and never an empty one.</summary>
    private static Error? CheckList<T>(IEnumerable<T>? items, string field, int max)
    {
        if (items is null)
            return null;
        var list = items.ToList();
        if (list.Count == 0 || list.Count > max)
            return ContentError.BlockLimit(field, $"Choose 1 to {max}, or leave out the field.");
        return list.Distinct().Count() == list.Count ? null : ContentError.BlockInvalid(field);
    }

    /// <summary>Text that is not written yet is missing and never empty.</summary>
    private static Error? CheckText(string? value, string field, int maxLength, bool lines = false) =>
        value is null ? null : CheckRequiredText(value, field, maxLength, lines);

    private static Error? CheckRequiredText(string? value, string field, int maxLength, bool lines = false)
    {
        // U+FEFF looks empty too.
        if (string.IsNullOrWhiteSpace(value?.Replace("\uFEFF", "", StringComparison.Ordinal)))
            return Error.Validation("text_required", "Enter text, or leave out the field.", field);
        if (value.Length > maxLength)
            return Error.Validation("text_too_long", $"Use at most {maxLength} characters.", field);
        return Tag().IsMatch(value) || value.Any(letter => IsControl(letter) && !(lines && letter == '\n'))
            ? Error.Validation("text_markup", "Enter plain text.", field)
            : null;
    }

    /// <summary>Also the two line breaks that Unicode does not count as control characters.</summary>
    private static bool IsControl(char letter) => char.IsControl(letter) || letter is '\u2028' or '\u2029';

    /// <summary>The start of a tag, a closing tag, a comment or a declaration. `a &lt; b` and `&lt;3` are ordinary text.</summary>
    [GeneratedRegex("<[A-Za-z/!?]")]
    private static partial Regex Tag();
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
internal sealed record GalleryImage([property: JsonRequired] Guid ImageId, [property: JsonRequired] string Alt);
