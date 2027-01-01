using Origin.Modules.Catalogue.Domain;

namespace Origin.Modules.UnitTests.Catalogue;

/// <summary>US-028-AC01: what the words of a search can mean. All text is in the normalized form.</summary>
public sealed class SearchTextTests
{
    private static readonly KnownWord[] Vocabulary =
    [
        Word("กาแฟ", category: true), Word("คัวออน"), Word("คัวกลาง"), Word("คัวกลางออน"),
        Word("light"), Word("medium"), Word("medium light"), Word("chiang rai")
    ];

    [Theory]
    [InlineData("light", "light: light")]
    [InlineData("medium light", "medium light: medium light")]
    [InlineData("medium roast light", "medium: medium | roast: | light: light")]
    [InlineData("chia", "chia: chiang rai")]
    [InlineData("medi", "medi: medium, medium light")]
    [InlineData("me", "me:")]
    public void AWordIsExactlyAKnownOneOrTheBeginningOfSome(string search, string expected) =>
        Assert.Equal(expected, Describe(SearchText.Read(search, Vocabulary)));

    [Theory]
    [InlineData("กาแฟคัวออน", "กาแฟ: กาแฟ | คัวออน: คัวออน")]
    [InlineData("กาแฟคัวกลางออน", "กาแฟ: กาแฟ | คัวกลางออน: คัวกลางออน")]
    [InlineData("กาแฟดอยชาง", "กาแฟ: กาแฟ | ดอยชาง:")]
    [InlineData("ดอยชาง", "")]
    public void ThaiWithoutSpacesIsSplitAtTheLongestKnownWords(string search, string expected)
    {
        var word = Assert.Single(SearchText.Read(search, Vocabulary));

        Assert.Equal((search, 0), (word.Text, word.Known.Count));
        Assert.Equal(expected, Describe(word.Parts));
    }

    private static KnownWord Word(string form, bool category = false) =>
        new("coffee", category ? null : Guid.NewGuid(), form);

    private static string Describe(IEnumerable<SearchedWord> words) => string.Join(" | ",
        words.Select(word => $"{word.Text}: {string.Join(", ", word.Known.Select(known => known.Form))}".TrimEnd()));
}
