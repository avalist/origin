namespace Origin.Modules.Catalogue.Domain;

/// <summary>A label, code or other word of a term, in the form that searches are compared with.</summary>
/// <param name="TermId">Null if it names the category itself.</param>
internal sealed record KnownWord(string Category, Guid? TermId, string Form);

/// <summary>One part of a search. A product must have it in its text, or have one of the terms or categories.</summary>
/// <param name="Known">The terms and categories that it can mean. Empty if it is only text.</param>
/// <param name="Parts">What to look for instead if no product has the whole. Empty if it has no known words inside.</param>
internal sealed record SearchedWord(string Text, IReadOnlyList<KnownWord> Known, IReadOnlyList<SearchedWord> Parts);

/// <summary>Finds out what a visitor may mean. Everything that it gets must be normalized by the same function.</summary>
internal static class SearchText
{
    public const int Length = 100;
    public const int Words = 8;

    /// <summary>A shorter word is found in text, but is too vague to stand for the beginning of a term.</summary>
    private const int ShortestBeginning = 3;

    /// <summary>A product must match every returned word.</summary>
    public static IReadOnlyList<SearchedWord> Read(string search, IEnumerable<KnownWord> vocabulary)
    {
        var known = vocabulary.Where(word => word.Form.Length > 0).ToLookup(word => word.Form, StringComparer.Ordinal);
        var words = search.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        List<SearchedWord> found = [];
        for (var start = 0; start < words.Length;)
        {
            var length = words.Length - start;
            while (length > 1 && !known.Contains(string.Join(' ', words, start, length)))
                length--;
            found.Add(ReadWord(string.Join(' ', words, start, length), known));
            start += length;
        }
        return found;
    }

    private static SearchedWord ReadWord(string text, ILookup<string, KnownWord> known)
    {
        var meanings = MeaningsOf(text, known);
        return new(text, meanings, meanings.Count > 0 ? [] : Split(text, known));
    }

    /// <summary>A word that is exactly a known one means nothing else: <c>light</c> is not <c>light medium</c>.</summary>
    private static List<KnownWord> MeaningsOf(string text, ILookup<string, KnownWord> known)
    {
        if (known.Contains(text))
            return [.. known[text]];
        return text.Length < ShortestBeginning
            ? []
            : [.. known.Where(group => group.Key.StartsWith(text, StringComparison.Ordinal)).SelectMany(group => group)];
    }

    /// <summary>Takes the longest known word at each place. What is left between them stays as it is.</summary>
    private static List<SearchedWord> Split(string text, ILookup<string, KnownWord> known)
    {
        List<SearchedWord> parts = [];
        var rest = 0;
        for (var at = 0; at < text.Length;)
        {
            var length = text.Length - at;
            while (length > 0 && !known.Contains(text.Substring(at, length)))
                length--;
            if (length == 0)
            {
                at++;
                continue;
            }
            AddRest(at);
            parts.Add(new(text.Substring(at, length), [.. known[text.Substring(at, length)]], []));
            at += length;
            rest = at;
        }
        if (parts.Count == 0)
            return [];
        AddRest(text.Length);
        return parts;

        void AddRest(int end)
        {
            if (end > rest)
                parts.Add(new(text[rest..end], MeaningsOf(text[rest..end], known), []));
        }
    }
}
