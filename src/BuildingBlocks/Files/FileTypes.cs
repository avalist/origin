using System.Buffers.Binary;
using System.Globalization;
using System.IO.Hashing;
using System.Text;

namespace Origin.BuildingBlocks.Files;

/// <summary>Decides the type of a file from its structure, never from its name. This does not find malware.</summary>
internal static class FileTypes
{
    public const string Pdf = "application/pdf";
    public const string Png = "image/png";
    public const string Jpeg = "image/jpeg";

    /// <summary>PDF readers look for the start and the end of a document within this many bytes.</summary>
    private const int PdfSearch = 1024;

    public static string Extension(string contentType) => contentType switch
    {
        Pdf => "pdf",
        Png => "png",
        Jpeg => "jpg",
        _ => throw new ArgumentOutOfRangeException(nameof(contentType))
    };

    /// <summary>The content type, or null for anything else, including a file that is cut off.</summary>
    public static string? Detect(ReadOnlySpan<byte> file)
    {
        if (IsPdf(file))
            return Pdf;
        // PDF readers would open such an image as a document.
        if (file[..Math.Min(PdfSearch, file.Length)].IndexOf("%PDF-"u8) >= 0)
            return null;
        if (IsPng(file))
            return Png;
        return IsJpeg(file) ? Jpeg : null;
    }

    /// <summary>The end of a PDF says where its object table starts, so a file that is cut off fails here.</summary>
    private static bool IsPdf(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith("%PDF-"u8))
            return false;

        var tail = file[Math.Max(0, file.Length - PdfSearch)..];
        var end = tail.LastIndexOf("%%EOF"u8);
        var start = tail.LastIndexOf("startxref"u8);
        if (end < 0 || start < 0 || start > end)
            return false;

        var number = Encoding.ASCII.GetString(tail[(start + "startxref"u8.Length)..end]).Trim();
        if (!int.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out var offset) || offset >= file.Length)
            return false;

        // Either the table itself, or a numbered object that holds a compressed one.
        return file[offset..].StartsWith("xref"u8) || char.IsAsciiDigit((char)file[offset]);
    }

    /// <summary>Walks the chunks and their checksums. The file must stop right after the end chunk.</summary>
    private static bool IsPng(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A]))
            return false;

        for (var at = 8; at + 12 <= file.Length;)
        {
            var length = BinaryPrimitives.ReadUInt32BigEndian(file[at..]);
            if (length > file.Length - at - 12)
                return false;

            var nameAndData = file.Slice(at + 4, 4 + (int)length);
            var checksum = BinaryPrimitives.ReadUInt32BigEndian(file[(at + 8 + (int)length)..]);
            if (Crc32.HashToUInt32(nameAndData) != checksum)
                return false;

            at += 12 + (int)length;
            if (nameAndData.StartsWith("IEND"u8))
                return at == file.Length;
        }

        return false;
    }

    /// <summary>Walks to the end marker. More data may follow, because phones append a second image there.</summary>
    private static bool IsJpeg(ReadOnlySpan<byte> file)
    {
        if (!file.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF]))
            return false;

        var imageData = false;
        var at = 2;
        while (at + 1 < file.Length)
        {
            var marker = file[at + 1];
            if (file[at] != 0xFF)
            {
                var next = imageData ? file[at..].IndexOf((byte)0xFF) : -1;
                if (next < 0)
                    return false;
                at += next;
            }
            else if (marker == 0xD9)
            {
                return imageData;
            }
            else if (marker == 0xFF)
            {
                // Padding before a marker.
                at++;
            }
            else if (marker is 0x00 or (>= 0xD0 and <= 0xD7))
            {
                // An escaped byte or a restart marker. Both exist only inside image data and have no length.
                if (!imageData)
                    return false;
                at += 2;
            }
            else
            {
                if (at + 4 > file.Length)
                    return false;
                var length = BinaryPrimitives.ReadUInt16BigEndian(file[(at + 2)..]);
                if (length < 2)
                    return false;
                imageData |= marker == 0xDA;
                at += 2 + length;
            }
        }

        return false;
    }
}
