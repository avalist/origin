using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Files;

/// <summary>A file whose type was decided from its content. Only such a file can be stored.</summary>
public sealed class PrivateFile
{
    public const int MaxSize = 10 * 1024 * 1024;

    private PrivateFile(ReadOnlyMemory<byte> content, string contentType)
    {
        Content = content;
        ContentType = contentType;
    }

    public ReadOnlyMemory<byte> Content { get; }

    public string ContentType { get; }

    /// <summary>Accepts a PDF, JPEG or PNG that is also declared as one. The caller has limited the size.</summary>
    public static Result<PrivateFile> Check(ReadOnlyMemory<byte> content, string? declaredType)
    {
        ArgumentOutOfRangeException.ThrowIfGreaterThan(content.Length, MaxSize);
        if (content.IsEmpty)
            return FileErrors.Empty;

        return FileTypes.Detect(content.Span) is { } type && type.Equals(declaredType, StringComparison.OrdinalIgnoreCase)
            ? new PrivateFile(content, type)
            : FileErrors.TypeInvalid;
    }
}
