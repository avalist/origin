using System.Text.RegularExpressions;

namespace Origin.Modules.Catalogue.Domain;

internal static partial class TaxonomySchema
{
    internal const int CodeLength = 40;
    internal const int LabelLength = 100;

    /// <summary>What visitors read. Categories are not terms, so operators cannot change them.</summary>
    internal static IReadOnlyDictionary<string, string> CategoryLabels { get; } = new Dictionary<string, string>
    {
        ["coffee"] = "กาแฟ", ["tea"] = "ชา", ["matcha"] = "มัทฉะ", ["craft_chocolate"] = "คราฟต์ช็อกโกแลต"
    };

    // These are the seller category codes. The catalogue owns the fields allowed within each category.
    internal static bool AllowsField(string? category, string? field) => category switch
    {
        "coffee" => field is "origin" or "process" or "roast" or "format" or "grind" or "taste" or "tag",
        "tea" => field is "origin" or "type" or "processing" or "format" or "taste" or "tag",
        "matcha" => field is "origin" or "intended_use" or "format" or "taste" or "tag",
        "craft_chocolate" => field is "cacao_origin" or "type" or "format" or "taste" or "tag",
        _ => false
    };

    internal static bool AllowsAddition(string? category, string? field) =>
        AllowsField(category, field) && field is not ("format" or "grind" or "taste");

    internal static bool IsCode(string? code) =>
        code is { Length: <= CodeLength } && CodePattern().IsMatch(code);

    internal static bool IsLabel(string? label) =>
        !string.IsNullOrWhiteSpace(label) && label.Length <= LabelLength && !label.Any(char.IsControl);

    [GeneratedRegex(@"\A[a-z][a-z0-9]*(?:_[a-z0-9]+)*\z", RegexOptions.NonBacktracking)]
    private static partial Regex CodePattern();
}
