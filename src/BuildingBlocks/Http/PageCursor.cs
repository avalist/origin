using System.Buffers.Text;
using System.Globalization;
using System.Text;

namespace Origin.BuildingBlocks.Http;

/// <summary>
/// The position after the last row of a page that lists the newest rows first. It holds nothing that the page did
/// not show.
/// </summary>
public readonly record struct PageCursor(DateTimeOffset OccurredAt, Guid Id)
{
    public string Write() => Base64Url.EncodeToString(
        Encoding.ASCII.GetBytes(string.Create(CultureInfo.InvariantCulture, $"{OccurredAt.UtcTicks}|{Id:N}")));

    public static bool TryRead(string value, out PageCursor cursor)
    {
        ArgumentNullException.ThrowIfNull(value);
        cursor = default;
        if (value.Length > 128 || !Base64Url.IsValid(value))
            return false;

        var parts = Encoding.ASCII.GetString(Base64Url.DecodeFromChars(value)).Split('|');
        if (parts.Length != 2 || !long.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks)
            || ticks > DateTime.MaxValue.Ticks || !Guid.TryParseExact(parts[1], "N", out var id))
            return false;

        cursor = new PageCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
        return true;
    }
}
