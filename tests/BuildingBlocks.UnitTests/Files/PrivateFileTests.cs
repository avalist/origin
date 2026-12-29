using System.Text;
using Origin.BuildingBlocks.Files;

namespace Origin.BuildingBlocks.UnitTests.Files;

/// <summary>TF-08-TC03. The samples are the smallest files with a complete structure.</summary>
public sealed class PrivateFileTests
{
    private const string Pdf = "application/pdf";
    private const string Png = "image/png";
    private const string Jpeg = "image/jpeg";

    private static readonly byte[] PdfFile = Latin("%PDF-1.4\n1 0 obj<<>>endobj\nxref\n0 1\ntrailer<<>>\nstartxref\n27\n%%EOF\n");

    // One grey pixel.
    private static readonly byte[] PngFile = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAAAAAA6fptVAAAACklEQVR4nGNgAAAAAgABSK+kcQAAAABJRU5ErkJggg==");

    private static readonly byte[] JpegFile =
        [0xFF, 0xD8, 0xFF, 0xE0, 0, 4, 1, 1, 0xFF, 0xDA, 0, 4, 1, 1, 0x12, 0xFF, 0x00, 0x34, 0xFF, 0xD9];

    public static TheoryData<string, byte[]> Complete { get; } = new()
    {
        { Pdf, PdfFile },
        { Png, PngFile },
        { Jpeg, JpegFile },
        // Phones append a second image.
        { Jpeg, [.. JpegFile, .. JpegFile] }
    };

    public static TheoryData<string, string, byte[]> Refused { get; } = new()
    {
        { "HTML with another name", Pdf, Latin("<html><script>alert(1)</script></html>") },
        { "a PDF that is cut off", Pdf, PdfFile[..^20] },
        { "a PNG that is cut off", Png, PngFile[..^8] },
        { "a JPEG that is cut off", Jpeg, JpegFile[..^2] },
        { "a PNG with more data after its end", Png, [.. PngFile, 1] },
        { "a JPEG that is also a PDF", Jpeg, [.. JpegFile, .. PdfFile] },
        { "a type other than the declared one", Png, JpegFile }
    };

    [Theory]
    [MemberData(nameof(Complete))]
    public void CompleteFileIsAccepted(string type, byte[] content)
    {
        Assert.True(PrivateFile.Check(content, type).TryGetValue(out var file));

        Assert.Equal(type, file.ContentType);
        Assert.Equal(content, file.Content.ToArray());
    }

    [Theory]
    [MemberData(nameof(Refused))]
    public void OtherFileIsRefused(string reason, string type, byte[] content) =>
        Assert.True(PrivateFile.Check(content, type).Errors is [{ Code: "file_type_invalid" }], reason);

    [Fact]
    public void EmptyFileIsRefused() =>
        Assert.Equal("file_empty", Assert.Single(PrivateFile.Check(Array.Empty<byte>(), Pdf).Errors).Code);

    private static byte[] Latin(string text) => Encoding.Latin1.GetBytes(text);
}
