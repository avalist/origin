using System.Globalization;

namespace Origin.Modules.Catalogue.Domain;

/// <summary>Prices are baht as text outside and whole satang inside, so no amount is ever rounded.</summary>
internal static class Thb
{
    /// <summary>Null unless the text is more than 0 baht with at most two decimals.</summary>
    public static long? ToSatang(string? thb)
    {
        if (string.IsNullOrEmpty(thb) || !thb.All(c => char.IsAsciiDigit(c) || c == '.'))
            return null;
        var point = thb.IndexOf('.');
        if (point == 0 || (point >= 0 && thb.Length - point is not (2 or 3)))
            return null;
        if (!decimal.TryParse(thb, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var baht)
            || baht <= 0 || baht > long.MaxValue / 100m)
            return null;
        return checked((long)(baht * 100m));
    }

    public static string Format(long satang) => (satang / 100m).ToString("F2", CultureInfo.InvariantCulture);
}
