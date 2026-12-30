using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Origin.BuildingBlocks.Results;

namespace Origin.Modules.Content.Domain;

/// <summary>One block of any type. <see cref="Check"/> refuses the fields that its type does not have.</summary>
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
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Guid[]? ChannelIds = null)
{
    public const string Hero = "hero";
    public const string Story = "story";
    public const string Gallery = "gallery";
    public const string Products = "products";
    public const string Announcement = "announcement";
    public const string Contact = "contact";

    private const int HeadingLength = 80;
    private const int AltLength = 150;

    public IEnumerable<Error> Check(string path)
    {
        string[]? fields = Type switch
        {
            Hero => ["heading", "text"],
            Story => ["heading", "text", "imageId", "imageAlt"],
            Gallery => ["heading", "images"],
            Products => ["heading", "productIds"],
            Announcement => ["text"],
            Contact => ["heading", "channelIds"],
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
            ("productIds", ProductIds), ("channelIds", ChannelIds)
        ];
        var foreign = sent.Where(field => field.Value is not null && !fields.Contains(field.Name)).ToList();
        if (foreign.Count > 0)
            return [.. errors.OfType<Error>(), .. foreign.Select(field => ContentError.BlockInvalid($"{path}.{field.Name}"))];

        errors.Add(CheckText(Heading, $"{path}.heading", HeadingLength, required: Type is Hero or Story));
        switch (Type)
        {
            case Hero:
                errors.Add(CheckText(Text, $"{path}.text", 300, required: false, lines: true));
                break;
            case Story:
                errors.Add(CheckText(Text, $"{path}.text", 3000, lines: true));
                // An image and its alternative text come together.
                if (ImageId is not null)
                    errors.Add(CheckText(ImageAlt, $"{path}.imageAlt", AltLength));
                else if (ImageAlt is not null)
                    errors.Add(ContentError.BlockInvalid($"{path}.imageAlt"));
                break;
            case Announcement:
                errors.Add(CheckText(Text, $"{path}.text", 200, lines: true));
                break;
            case Gallery:
                errors.Add(CheckList(Images?.Select(image => image?.ImageId), $"{path}.images", 2, 8));
                errors.AddRange((Images ?? []).Select((image, index) => image is null
                    ? ContentError.BlockInvalid($"{path}.images[{index}]")
                    : CheckText(image.Alt, $"{path}.images[{index}].alt", AltLength)));
                break;
            case Products:
                errors.Add(CheckList(ProductIds, $"{path}.productIds", 1, 12));
                break;
            default:
                errors.Add(CheckList(ChannelIds, $"{path}.channelIds", 1, 8));
                break;
        }

        return errors.OfType<Error>();
    }

    private static Error? CheckList<T>(IEnumerable<T>? items, string field, int min, int max)
    {
        var list = items?.ToList() ?? [];
        if (list.Count < min || list.Count > max)
            return ContentError.BlockLimit(field, $"Choose {min} to {max}.");
        return list.Distinct().Count() == list.Count ? null : ContentError.BlockInvalid(field);
    }

    private static Error? CheckText(string? value, string field, int maxLength, bool required = true, bool lines = false)
    {
        if (value is null && !required)
            return null;
        // The CMS also counts U+FEFF as a space.
        if (string.IsNullOrWhiteSpace(value?.Replace("\uFEFF", "", StringComparison.Ordinal)))
            return Error.Validation("text_required", "Enter text, or leave out an optional field.", field);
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
