using Origin.BuildingBlocks.Results;

namespace Origin.BuildingBlocks.Files;

public static class FileErrors
{
    public static readonly Error Unavailable = Error.Unavailable("files_unavailable", "Files cannot be used right now");

    public static readonly Error Empty = Error.Rejected("file_empty", "The file is empty");

    public static readonly Error TypeInvalid = Error.Rejected("file_type_invalid", "The file must be a complete PDF, JPEG or PNG");
}
