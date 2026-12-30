using System.Text.Json;
using Origin.Modules.Content.Domain;

namespace Origin.Modules.UnitTests.Content;

/// <summary>US-021-AC03 and US-022-AC02: what a storefront may hold, and how its content is identified.</summary>
public sealed class StorefrontContentTests
{
    private static readonly Guid Id = Guid.Parse("0198a000-0000-7000-8000-000000000001");

    [Fact]
    public void EveryBlockTypeIsAcceptedAtItsLimits()
    {
        Guid[] ids = [.. Enumerable.Range(0, 12).Select(_ => Guid.NewGuid())];
        var alt = new string('a', 150);
        var heading = new string('h', 80);
        StorefrontBlock[] blocks =
        [
            Block("hero", heading, "a < b <3\n" + new string('t', 291)),
            Block("story", heading, new string('t', 3000)) with { ImageId = Id, ImageAlt = alt },
            Block("gallery") with { Images = [.. ids.Take(8).Select(id => new GalleryImage(id, alt))] },
            Block("products") with { ProductIds = ids },
            Block("announcement", text: new string('t', 200)),
            Block("contact") with { ChannelIds = ids[..8] },
            .. Enumerable.Range(0, 6).Select(_ => Block("announcement", text: "x"))
        ];

        Assert.Empty(Problems(blocks));
        Assert.Equal(["block_limit blocks"], Problems([.. blocks, Block("announcement", text: "x")]));
    }

    public static TheoryData<string, string> BrokenBlocks { get; } = new()
    {
        { """{"type":"html"}""", "block_invalid blocks[0].type" },
        { """{"type":"hero","schemaVersion":2,"heading":"x"}""", "block_invalid blocks[0].schemaVersion" },
        { """{"type":"hero","hidden":true}""", "block_invalid blocks[0].hidden" },
        { """{"type":"story","hidden":false}""", "block_invalid blocks[0].hidden" },
        { """{"type":"hero","heading":" \uFEFF"}""", "text_required blocks[0].heading" },
        { """{"type":"hero","heading":"x","text":""}""", "text_required blocks[0].text" },
        { """{"type":"hero","heading":"a\nb"}""", "text_markup blocks[0].heading" },
        { """{"type":"hero","heading":"x","text":"a\tb"}""", "text_markup blocks[0].text" },
        { """{"type":"hero","heading":"x","text":"a\u2028b"}""", "text_markup blocks[0].text" },
        { """{"type":"hero","heading":"<B>x"}""", "text_markup blocks[0].heading" },
        { """{"type":"hero","heading":"x","text":"</p>"}""", "text_markup blocks[0].text" },
        { """{"type":"hero","heading":"x","text":"<!-- x"}""", "text_markup blocks[0].text" },
        { """{"type":"hero","heading":"x","productIds":[]}""", "block_invalid blocks[0].productIds" },
        { """{"type":"story","hidden":true,"text":"<b>x"}""", "text_markup blocks[0].text" },
        { """{"type":"story","heading":"x","text":"x","imageAlt":"x"}""", "block_invalid blocks[0].imageAlt" },
        { """{"type":"gallery","images":[]}""", "block_limit blocks[0].images" },
        { """{"type":"gallery","images":[{"imageId":"0198a000-0000-7000-8000-000000000001","alt":" "}]}""", "text_required blocks[0].images[0].alt" },
        { """{"type":"products","productIds":[]}""", "block_limit blocks[0].productIds" },
        { """{"type":"contact","channelIds":["0198a000-0000-7000-8000-000000000001","0198a000-0000-7000-8000-000000000001"]}""", "block_invalid blocks[0].channelIds" }
    };

    [Theory]
    [MemberData(nameof(BrokenBlocks))]
    public void ABrokenRuleNamesItsField(string block, string expected)
    {
        var json = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(block)!;
        json.TryAdd("id", JsonSerializer.SerializeToElement(Id));
        json.TryAdd("schemaVersion", JsonSerializer.SerializeToElement(1));

        Assert.Equal([expected], Problems(JsonSerializer.SerializeToElement(json).Deserialize<StorefrontBlock>(StorefrontContent.Json)!));
    }

    /// <summary>US-022-AC07 and AC08. All of them can be saved, but customers would see only the complete ones.</summary>
    [Fact]
    public void UnfinishedBlocksAreAcceptedAndNotComplete()
    {
        GalleryImage described = new(Guid.NewGuid(), "x"), other = new(Guid.NewGuid(), "x");
        StorefrontBlock[] unfinished =
        [
            Block("hero"), Block("story", "x"), Block("story", "x", "x") with { ImageId = Id }, Block("gallery"),
            Block("gallery") with { Images = [described] },
            Block("gallery") with { Images = [described, other with { Alt = "" }] },
            Block("products"), Block("announcement"), Block("contact")
        ];
        StorefrontBlock[] complete =
        [
            Block("hero", "x"), Block("story", "x", "x"), Block("story", "x", "x") with { ImageId = Id, ImageAlt = "x" },
            Block("gallery") with { Images = [described, other] }, Block("products") with { ProductIds = [Id] },
            Block("announcement", text: "x"), Block("contact") with { ChannelIds = [Id] }
        ];

        Assert.Empty(Problems(unfinished));
        Assert.Empty(Problems(complete));
        Assert.DoesNotContain(unfinished, block => block.IsComplete());
        Assert.All(complete, block => Assert.True(block.IsComplete(), block.Type));
    }

    [Fact]
    public void ATemplateIsKnownAndHoldsEachTypeOnce()
    {
        StorefrontBlock[] twice = [Block("announcement", text: "x"), Block("announcement", text: "y")];

        Assert.Empty(Problems(twice));
        foreach (var template in (string[])["products", "story", "gallery"])
        {
            Assert.Empty(ProblemsOf(new StorefrontContent(1, new("cream", Template: template), twice[..1])));
            Assert.Equal(["block_limit blocks"], ProblemsOf(new StorefrontContent(1, new("cream", Template: template), twice)));
        }

        Assert.Equal(["block_invalid theme.template"], ProblemsOf(new StorefrontContent(1, new("cream", Template: "Story"), [])));
    }

    [Theory]
    [InlineData("heading", 81)]
    [InlineData("text", 301)]
    public void TextThatIsTooLongIsRefused(string field, int length)
    {
        var text = new string('x', length);

        Assert.Equal([$"text_too_long blocks[0].{field}"],
            Problems(field == "heading" ? Block("hero", text) : Block("hero", "x", text)));
    }

    [Fact]
    public void ThemesAndRepeatedBlocksAreChecked()
    {
        var hero = Block("hero", "x");

        Assert.Equal(["block_limit blocks"], Problems(hero, Block("hero", "y")));
        Assert.Equal(["block_invalid blocks"], Problems(hero, Block("announcement", text: "x") with { Id = hero.Id }));
        Assert.Equal(["block_invalid blocks[0]"], ProblemsOf(new StorefrontContent(1, new("cream"), [null!])));
        foreach (var palette in (string[])["#f5ede1", "Cream", ""])
            Assert.Equal(["palette_unknown theme.palette"], ProblemsOf(new StorefrontContent(1, new(palette), [])));
    }

    /// <summary>The expected value was calculated outside .NET. Saved versions hold it, so it must never change.</summary>
    [Fact]
    public void TheFingerprintDependsOnTheContentAndNotOnTheOrderOfFields()
    {
        const string json = """
            {"theme":{"logoImageId":null,"palette":"forest"},"schemaVersion":1,"blocks":[{"type":"hero","text":"หนึ่ง\nสอง <3",
            "schemaVersion":1,"heading":"กาแฟ \"ดอย\" \\ 😀","id":"0198a000-0000-7000-8000-000000000001"}]}
            """;
        var content = JsonSerializer.Deserialize<StorefrontContent>(json, StorefrontContent.Json)!;

        Assert.Equal("9825d0955d4c416087afc0f5848e8b04acef5aca55a7303cf788a9a7af86148f", content.Fingerprint());
        Assert.NotEqual(content.Fingerprint(), (content with { Theme = new("cream") }).Fingerprint());
    }

    private static StorefrontBlock Block(string type, string? heading = null, string? text = null) =>
        new(Guid.NewGuid(), type, 1, heading, text);

    private static IEnumerable<string> Problems(params StorefrontBlock[] blocks) => ProblemsOf(new StorefrontContent(1, new("cream"), blocks));

    private static IEnumerable<string> ProblemsOf(StorefrontContent content) => content.Check().Select(error => $"{error.Code} {error.Field}");
}
