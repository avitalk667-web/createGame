using System.Globalization;

namespace PortalX.Server.Demo;

/// <summary>What the taste's finish screen needs for the Hanukkah countdown (all times UTC, the server's clock included).</summary>
public sealed record HanukkahInfo(bool Enabled, DateTime StartsAt, DateTime EndsAt, DateTime ServerNow, string Phase, string StartsAtText, string Source);

/// <summary>
/// The start of Hanukkah for the pre-order campaign on the taste's finish screen. By default it comes from the Hebrew
/// calendar: the first candle is lit on the evening that opens 25 Kislev, i.e. on the Gregorian day of 24 Kislev, at
/// Hanukkah:CandleLightingTime (Israel time, default 16:30). Everything is set in one place, the "Hanukkah" section:
/// <list type="bullet">
/// <item>Hanukkah:Enabled — false hides the countdown and the Hanukkah words (default true).</item>
/// <item>Hanukkah:StartsAt — an exact Israel local time ("2026-12-04T16:30") that overrides the calendar.</item>
/// <item>Hanukkah:CandleLightingTime — "HH:mm" in Israel time on the eve (default "16:30").</item>
/// </list>
/// The holiday lasts eight days; after it ends the next year's date is used.
/// </summary>
public sealed class HanukkahPromo(IConfiguration config)
{
    public const int Days = 8;
    private static readonly HebrewCalendar Hebrew = new();
    private const int Kislev = 3; // Tishrei = 1, Cheshvan = 2, Kislev = 3 in every year (Adar II comes later)

    public HanukkahInfo Get(DateTime nowUtc)
    {
        nowUtc = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);
        var enabled = !bool.TryParse(config["Hanukkah:Enabled"], out var e) || e;
        var (start, source) = Configured() is { } fixedStart ? (fixedStart, "config") : (FromCalendar(nowUtc), "hebrew-calendar");
        var end = start.AddDays(Days);
        var phase = nowUtc < start ? "before" : nowUtc < end ? "during" : "after";
        var local = ToIsrael(start);
        var text = local.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture) + " בשעה " + local.ToString("HH:mm", CultureInfo.InvariantCulture);
        return new HanukkahInfo(enabled, start, end, nowUtc, phase, text, source);
    }

    /// <summary>The next (or current) Hanukkah from the Hebrew calendar: the eve of 25 Kislev, at the candle lighting time.</summary>
    public DateTime FromCalendar(DateTime nowUtc)
    {
        var today = ToIsrael(nowUtc).Date;
        var year = Hebrew.GetYear(today);
        var start = StartOf(year);
        // this Hebrew year's Hanukkah is over: the next one
        if (nowUtc >= start.AddDays(Days)) start = StartOf(year + 1);
        return start;
    }

    /// <summary>The first candle of Hebrew year <paramref name="hebrewYear"/> (UTC): 24 Kislev, in the evening, Israel time.</summary>
    public DateTime StartOf(int hebrewYear)
    {
        var eve = Hebrew.ToDateTime(hebrewYear, Kislev, 24, 0, 0, 0, 0);
        return FromIsrael(eve.Date + CandleTime());
    }

    private TimeSpan CandleTime() =>
        TimeSpan.TryParseExact(config["Hanukkah:CandleLightingTime"] ?? "", @"hh\:mm", CultureInfo.InvariantCulture, out var t) && t < TimeSpan.FromDays(1)
            ? t : new TimeSpan(16, 30, 0);

    private DateTime? Configured()
    {
        var raw = config["Hanukkah:StartsAt"];
        if (string.IsNullOrWhiteSpace(raw)) return null;
        return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out var local)
            ? FromIsrael(DateTime.SpecifyKind(local, DateTimeKind.Unspecified)) : null;
    }

    private static TimeZoneInfo Israel()
    {
        try { return TimeZoneInfo.FindSystemTimeZoneById("Asia/Jerusalem"); }
        catch (Exception)
        {
            try { return TimeZoneInfo.FindSystemTimeZoneById("Israel Standard Time"); }
            catch (Exception) { return TimeZoneInfo.CreateCustomTimeZone("IL", TimeSpan.FromHours(2), "IL", "IL"); }
        }
    }

    private static DateTime ToIsrael(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Israel());

    private static DateTime FromIsrael(DateTime local) =>
        DateTime.SpecifyKind(TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), Israel()), DateTimeKind.Utc);
}
