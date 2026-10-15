// Mirrors the reference's src/ui/format.ts
using System.Globalization;

namespace SalesManagement.Shared;

/// <summary>en-US display formats matching the reference's Intl.NumberFormat / Intl.DateTimeFormat output.</summary>
public static class Format
{
    private static readonly CultureInfo EnUs = CultureInfo.GetCultureInfo("en-US");

    /// <summary>
    /// Intl rounds the shortest round-trip decimal form of the number half away from zero ("halfExpand"),
    /// so 1.005 becomes 1.01. Decimal arithmetic reproduces that; huge values fall back to double formatting.
    /// </summary>
    private static string Number(double n, int minFraction, int maxFraction)
    {
        if (double.IsNaN(n)) return "NaN";
        if (double.IsInfinity(n)) return n > 0 ? "∞" : "-∞";
        var sign = double.IsNegative(n) ? "-" : "";
        var abs = Math.Abs(n);
        var fmt = "#,##0" + (maxFraction > 0 ? "." + new string('0', minFraction) + new string('#', maxFraction - minFraction) : "");
        string body;
        if (abs < 7.9e27 && decimal.TryParse(abs.ToString("R", CultureInfo.InvariantCulture), NumberStyles.Float, CultureInfo.InvariantCulture, out var dec))
            body = Math.Round(dec, maxFraction, MidpointRounding.AwayFromZero).ToString(fmt, EnUs);
        else
            body = abs.ToString(fmt, EnUs);
        return sign + body;
    }

    private static string Currency(double n, int minFraction, int maxFraction)
    {
        var s = Number(n, minFraction, maxFraction);
        return s.StartsWith('-') ? "-$" + s[1..] : "$" + s;
    }

    /// <summary>$1,234.50</summary>
    public static string Usd(double n) => Currency(n, 2, 2);
    /// <summary>$1,235 (no decimals)</summary>
    public static string Usd0(double n) => Currency(n, 0, 0);
    /// <summary>1,234.568 (grouping, up to 3 decimals)</summary>
    public static string Num(double n) => Number(n, 0, 3);
    /// <summary>Oct 6, 2026</summary>
    public static string ShortDate(DateTime d) => d.ToString("MMM d, yyyy", EnUs);
    /// <summary>Oct 6, 2026, 3:05 PM (plain space before AM/PM, as browsers render it)</summary>
    public static string DateTime(DateTime d) => d.ToString("MMM d, yyyy, h:mm tt", EnUs);

    /// <summary>
    /// Readable zone name. The reference uses Intl's long timeZoneName ("India Standard Time") with the IANA id as fallback;
    /// .NET has no Intl equivalent, so this returns TimeZoneInfo.Local.StandardName, then DisplayName, then Id
    /// (the text can differ from the browser's, e.g. no daylight-time name in summer).
    /// </summary>
    public static string TimeZoneName()
    {
        var tz = TimeZoneInfo.Local;
        if (!string.IsNullOrWhiteSpace(tz.StandardName)) return tz.StandardName;
        if (!string.IsNullOrWhiteSpace(tz.DisplayName)) return tz.DisplayName;
        return tz.Id;
    }

    public static string RelativeDays(DateTime d, DateTime now)
    {
        var days = (int)Math.Round((now.Date - d.Date).TotalDays);
        return days <= 0 ? "Today" : days == 1 ? "Yesterday" : $"{days} days ago";
    }
}
