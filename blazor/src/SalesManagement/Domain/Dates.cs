// Mirrors the reference's src/domain/dates.ts
using System.Globalization;

namespace SalesManagement.Domain;

/// <summary>Local (offset-less) ISO date-time helpers. Stored values look like 2026-03-14T10:30:00.</summary>
public static class Dates
{
    private static string Pad(int n) => n.ToString("00", CultureInfo.InvariantCulture);

    public static string ToLocalIso(DateTime d) =>
        $"{d.Year.ToString(CultureInfo.InvariantCulture)}-{Pad(d.Month)}-{Pad(d.Day)}T{Pad(d.Hour)}:{Pad(d.Minute)}:{Pad(d.Second)}";

    /// <summary>
    /// Parses "YYYY-MM-DD" or "YYYY-MM-DDTHH:mm[:ss]" as a local wall-clock time (Kind Unspecified).
    /// Out-of-range parts roll over as JavaScript's Date constructor does.
    /// </summary>
    public static DateTime ParseLocal(string iso)
    {
        var parts = iso.Split('T');
        var date = parts[0];
        var time = parts.Length > 1 ? parts[1] : "00:00:00";
        var dp = date.Split('-').Select(Num).ToArray();
        var tp = time.Split(':').Select(Num).ToArray();
        int y = dp[0], m = dp[1], d = dp[2];
        int hh = tp[0], mm = tp[1], ss = tp.Length > 2 ? tp[2] : 0;
        return new DateTime(y, 1, 1, 0, 0, 0, DateTimeKind.Unspecified)
            .AddMonths(m - 1).AddDays(d - 1).AddHours(hh).AddMinutes(mm).AddSeconds(ss);
    }

    private static int Num(string s) => (int)double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

    public static string AddDays(string iso, int days)
    {
        var d = ParseLocal(iso).AddDays(days);
        return iso.Length <= 10 ? ToLocalIso(d)[..10] : ToLocalIso(d);
    }

    public static string MonthKey(string iso) => iso.Length > 7 ? iso[..7] : iso;

    /// <summary>The 12 calendar months ending with the month of <paramref name="now"/>, oldest first, as YYYY-MM.</summary>
    public static IReadOnlyList<string> TrailingMonths(DateTime now)
    {
        var out_ = new List<string>(12);
        var first = new DateTime(now.Year, now.Month, 1);
        for (var i = 11; i >= 0; i--)
        {
            var d = first.AddMonths(-i);
            out_.Add($"{d.Year.ToString(CultureInfo.InvariantCulture)}-{Pad(d.Month)}");
        }
        return out_;
    }

    private static readonly string[] Months = ["Jan", "Feb", "Mar", "Apr", "May", "Jun", "Jul", "Aug", "Sep", "Oct", "Nov", "Dec"];

    public static string MonthLabel(string key)
    {
        var p = key.Split('-');
        var y = p[0].TrimStart('0') is { Length: > 0 } t ? t : "0"; // String(Number(y))
        var m = Num(p[1]);
        return $"{Months[m - 1]} {(y.Length > 2 ? y[2..] : "")}";
    }

    /// <summary>Whole calendar days from a to b (date parts only).</summary>
    public static int DaysBetween(DateTime a, DateTime b) => (int)Math.Round((b.Date - a.Date).TotalDays);
}
