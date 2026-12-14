using Kosher.Zmanim;
using Kosher.Zmanim.HebrewCalendar;
using ZmanimTray.Models;

namespace ZmanimTray.Services;

/// <summary>
/// Zmanim of the Zemaneh Yosef (Rabbi Ovadiah Yosef Calendar) apps that ComprehensiveZmanimCalendar lacks, ported from
/// their ROZmanimCalendar, and the Amudei Horaah versions of the 72-zmaniyot zmanim (Settings › Advanced).
/// shortcut: without their location server, there is no visible sunrise, terrain base level or haze delay; plain
/// sunrise/sunset and degrees are used, which is what their apps fall back to without it.
/// </summary>
public static class ZemanehYosef
{
    delegate DateTimeOffset? Calc(ComprehensiveZmanimCalendar cal, DateOnly date, AppSettings s);

    static readonly (string Id, string Name, Calc Calc)[] Added =
    [
        ("ZYMisheyakir66Zmanis", "Misheyakir 66 Zmanis", (c, _, s) => s.AmudeiHoraah ? Misheyakir(c, s, 11.0 / 12) : c.GetZmanisBasedOffset(-1.1)),
        ("ZYMisheyakir60Zmanis", "Misheyakir 60 Zmanis", (c, _, s) => s.AmudeiHoraah ? Misheyakir(c, s, 5.0 / 6) : c.GetZmanisBasedOffset(-1)),
        ("ZYPlagHaminchaYalkutYosef", "Plag Hamincha Yalkut Yosef", (c, _, s) => PlagYalkutYosef(c, s)),
        ("ZYTzais13Point5Zmanis", "Tzais 13.5 Zmanis", (c, _, s) => Tzais13Point5(c, s)),
        ("ZYTzais20Zmanis", "Tzais 20 Zmanis", (c, _, s) => s.AmudeiHoraah ? AfterSunset(c, s, 5.075)
            : AstronomicalCalendar.GetTimeOffset(Sunset(c, s), c.GetShaahZmanisGRA() / 60 * 20)),
        ("ZYTzaisShabbos", "Tzais Shabbos", (c, d, s) => EndsToday(d, s) ? Sunset(c, s)?.AddMinutes(s.ShabbosEndMinutes) : null),
        ("ZYTzaisShabbosAmudeiHoraah", "Tzais Shabbos Amudei Horaah", (c, d, s) => EndsToday(d, s) ? TzaisShabbosAmudeiHoraah(c, s) : null),
        ("ZYTzaisRabbeinuTamAmudeiHoraah", "Tzais Rabbeinu Tam Amudei Horaah", (c, _, s) => Earlier(c.GetTzais72Minutes(), Tzais72(c, s))),
    ];

    /// <summary>Zmanim the Amudei Horaah setting changes, as their calendars calculate them.</summary>
    static readonly Dictionary<string, Calc> AmudeiHoraah = new()
    {
        ["GetAlos72Zmanis"] = (c, _, s) => Alos(c, s),
        ["GetTzais72Zmanis"] = (c, _, s) => Tzais72(c, s),
        ["GetSofZmanShmaMGA72MinutesZmanis"] = (c, _, s) => c.GetSofZmanShma(Alos(c, s), Tzais72(c, s)),
        ["GetSofZmanTfilaMGA72MinutesZmanis"] = (c, _, s) => c.GetSofZmanTfila(Alos(c, s), Tzais72(c, s)),
        // The library's own versions return null except on Erev Pesach.
        ["GetSofZmanAchilasChametzMGA72MinutesZmanis"] = (c, _, s) =>
            c.GetSofZmanAchilasChametzMGA72MinutesZmanis() is null ? null : c.GetSofZmanTfila(Alos(c, s), Tzais72(c, s)),
        ["GetSofZmanBiurChametzMGA72MinutesZmanis"] = (c, _, s) =>
            c.GetSofZmanBiurChametzMGA72MinutesZmanis() is null ? null : c.GetShaahZmanisBasedZman(Alos(c, s), Tzais72(c, s), 5),
    };

    public static IEnumerable<ZmanDef> Zmanim => Added.Select(z => new ZmanDef(z.Id, z.Name, null, null));

    /// <summary>The ids that only have a time on the day Shabbos or Yom Tov ends.</summary>
    public static bool IsShabbosEnd(string id) => id is "ZYTzaisShabbos" or "ZYTzaisShabbosAmudeiHoraah";

    /// <summary>The zman's time when it is one of these, else null (and <paramref name="handled"/> false).</summary>
    public static DateTimeOffset? Compute(string id, ComprehensiveZmanimCalendar cal, DateOnly date, AppSettings s, out bool handled)
    {
        var calc = Array.Find(Added, z => z.Id == id).Calc
                   ?? (s.AmudeiHoraah && AmudeiHoraah.TryGetValue(id, out var ah) ? ah : null);
        handled = calc is not null;
        return calc?.Invoke(cal, date, s);
    }

    /// <summary>Shabbos or Yom Tov ends tonight (not going into another day of Shabbos or Yom Tov).</summary>
    static bool EndsToday(DateOnly date, AppSettings s)
    {
        var jc = new JewishCalendar(date) { InIsrael = s.InIsrael };
        return jc.IsAssurBemelacha() && !jc.IsTomorrowShabbosOrYomTov();
    }

    static DateTimeOffset? Sunrise(ComprehensiveZmanimCalendar c, AppSettings s) => s.UseElevation ? c.GetSunrise() : c.GetSeaLevelSunrise();
    static DateTimeOffset? Sunset(ComprehensiveZmanimCalendar c, AppSettings s) => s.UseElevation ? c.GetSunset() : c.GetSeaLevelSunset();
    static DateTimeOffset? Earlier(DateTimeOffset? a, DateTimeOffset? b) => a is null || b is null ? a ?? b : a < b ? a : b;

    /// <summary>
    /// Amudei Horaah: an offset in seasonal minutes, the part of a shaah zmanis that the sun takes to reach
    /// <paramref name="degrees"/> below the horizon on the equinox (March 17) at this place.
    /// </summary>
    static TimeSpan? Offset(ComprehensiveZmanimCalendar c, double degrees, bool sunset, double fraction)
    {
        var equinox = (ComprehensiveZmanimCalendar)c.Clone();
        equinox.LocalDate = new DateOnly(c.LocalDate.Year, 3, 17);
        double percent = equinox.GetPercentOfShaahZmanisFromDegrees(degrees, sunset);
        return percent == double.Epsilon || c.GetShaahZmanisGRA() is not { } hour ? null : hour * percent * fraction;
    }

    static DateTimeOffset? AfterSunset(ComprehensiveZmanimCalendar c, AppSettings s, double degrees) =>
        AstronomicalCalendar.GetTimeOffset(Sunset(c, s), Offset(c, degrees, true, 1));

    /// <summary>Dawn: the equinox 16.04° offset, never later than the sun at 8.5° (else the previous solar midnight).</summary>
    static DateTimeOffset? Alos(ComprehensiveZmanimCalendar c, AppSettings s)
    {
        if (!s.AmudeiHoraah) return c.GetZmanisBasedOffset(-1.2);
        var floor = c.GetSunriseOffsetByDegrees(AstronomicalCalendar.GeometricZenith + 8.5);
        if (floor is null)
        {
            var yesterday = (ComprehensiveZmanimCalendar)c.Clone();
            yesterday.LocalDate = c.LocalDate.AddDays(-1);
            return yesterday.GetSolarMidnight();
        }
        var seasonal = AstronomicalCalendar.GetTimeOffset(Sunrise(c, s), -Offset(c, 16.04, false, 1));
        return Earlier(seasonal, floor);
    }

    /// <summary>Rabbeinu Tam: the equinox 16.04° offset, never before the sun is at 8.5° (else solar midnight).</summary>
    static DateTimeOffset? Tzais72(ComprehensiveZmanimCalendar c, AppSettings s)
    {
        if (!s.AmudeiHoraah) return c.GetZmanisBasedOffset(1.2);
        var floor = c.GetSunsetOffsetByDegrees(AstronomicalCalendar.GeometricZenith + 8.5);
        if (floor is null) return c.GetSolarMidnight();
        var seasonal = AfterSunset(c, s, 16.04);
        return seasonal is null || seasonal < floor ? floor : seasonal;
    }

    /// <summary>Misheyakir as a part of the time from dawn to sunrise, counted back from sunrise.</summary>
    static DateTimeOffset? Misheyakir(ComprehensiveZmanimCalendar c, AppSettings s, double fraction) =>
        Alos(c, s) is { } alos && Sunrise(c, s) is { } sunrise ? sunrise - (sunrise - alos) * fraction : null;

    static DateTimeOffset? Tzais13Point5(ComprehensiveZmanimCalendar c, AppSettings s) =>
        s.AmudeiHoraah ? AfterSunset(c, s, 3.7) : c.GetZmanisBasedOffset(0.225);

    /// <summary>Yalkut Yosef: 1.25 seasonal hours (sunrise to sunset) before tzais 13.5 zmaniyos.</summary>
    static DateTimeOffset? PlagYalkutYosef(ComprehensiveZmanimCalendar c, AppSettings s) =>
        c.GetTemporalHour(Sunrise(c, s), Sunset(c, s)) is { } hour
            ? AstronomicalCalendar.GetTimeOffset(Tzais13Point5(c, s), -(hour * 1.25))
            : null;

    /// <summary>
    /// Rabbi Dahan's end of Shabbos: the sun at 7.165° (5.2° where it never gets that low before solar midnight),
    /// never earlier than 20 minutes after sunset and never later than solar midnight.
    /// </summary>
    static DateTimeOffset? TzaisShabbosAmudeiHoraah(ComprehensiveZmanimCalendar c, AppSettings s)
    {
        var midnight = c.GetSolarMidnight();
        DateTimeOffset? AtDegrees(double degrees)
        {
            var t = c.GetSunsetOffsetByDegrees(AstronomicalCalendar.GeometricZenith + degrees);
            return t is null || (midnight is not null && t > midnight) ? (degrees > 5.2 ? AtDegrees(5.2) : midnight) : t;
        }
        var tzais = AtDegrees(7.165);
        if (tzais is null) return null;
        var twenty = Sunset(c, s)?.AddMinutes(20);
        if (twenty > tzais) return twenty;
        return midnight < tzais ? midnight : tzais;
    }
}
