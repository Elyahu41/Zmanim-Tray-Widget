using System.Reflection;
using System.Text.RegularExpressions;
using Kosher.Zmanim;
using Kosher.Zmanim.HebrewCalendar;
using Kosher.Zmanim.Util;
using ZmanimTray.Models;

namespace ZmanimTray.Services;

/// <summary>A zman in the list. <see cref="Method"/> is null for the ones <see cref="ZemanehYosef"/> calculates.</summary>
public sealed record ZmanDef(string Id, string EnglishName, MethodInfo? Method, string? Caution)
{
    public string HebrewName { get; } = HebrewZmanNames.Translate(EnglishName);
    public string SephardiEnglishName { get; } = SephardiZmanNames.FromEnglish(EnglishName);
    public string SephardiHebrewName { get; } = SephardiZmanNames.FromHebrew(HebrewZmanNames.Translate(EnglishName));

    /// <summary>Set from the settings: show the Sephardi forms of the names.</summary>
    public static bool Sephardi { get; set; }

    /// <summary>Set from the settings: shown after "Tzais Shabbos", whose time it sets.</summary>
    public static double ShabbosEndMinutes { get; set; } = 40;

    public string Name => (Loc.IsHebrew, Sephardi) switch
    {
        (true, false) => HebrewName,
        (true, true) => SephardiHebrewName,
        (false, true) => SephardiEnglishName,
        _ => EnglishName,
    } + (Id == "ZYTzaisShabbos" ? $" ({ShabbosEndMinutes.ToString(System.Globalization.CultureInfo.InvariantCulture)})" : "");
}

public sealed record ZmanResult(ZmanDef Def, DateTimeOffset? Time);

/// <summary>
/// A month's Kiddush Levana window. <see cref="IsOpen"/>: it can be said now, until <see cref="End"/>.
/// <see cref="LastNight"/> is set when it lasts the whole night of the 15th: the evening that night begins.
/// </summary>
public sealed record KiddushLevanaInfo(bool IsOpen, DateTimeOffset Start, DateTimeOffset End, DateTimeOffset Molad, DateOnly? LastNight)
{
    /// <summary>When the start time comes after the moon has set: when it set. Null when the moon is up then.</summary>
    public DateTimeOffset? MoonSetBeforeStart { get; init; }
    /// <summary>With <see cref="MoonSetBeforeStart"/>: when the moon rises again after the start time.</summary>
    public DateTimeOffset? MoonRiseAfterStart { get; init; }

    /// <summary>The moon's age in days at <paramref name="now"/> (0 = new moon, about 14.8 = full).</summary>
    public double MoonAge(DateTimeOffset now)
    {
        const double month = 29.530594;
        return (((now - Molad).TotalDays % month) + month) % month;
    }
}

/// <summary>
/// Every zman the ComprehensiveZmanimCalendar class offers: each public, parameterless
/// method that returns a time, including the ones it inherits.
/// </summary>
public static partial class ZmanCatalog
{
    static readonly Dictionary<string, string> NameOverrides = new()
    {
        ["GetSeaLevelSunrise"] = "Sunrise (Sea Level)",
        ["GetSeaLevelSunset"] = "Sunset (Sea Level)",
        ["GetSunrise"] = "Sunrise (Elevation)",
        ["GetSunset"] = "Sunset (Elevation)",
        ["GetSunTransit"] = "Chatzos Hayom Astronomical",
        ["GetChatzosHayom"] = "Chatzos Hayom",
        ["GetChatzosHayomAsHalfDay"] = "Chatzos Hayom (Half Day)",
        ["GetFixedLocalChatzosHayom"] = "Chatzos Hayom (Fixed Local)",
        ["GetChatzosHalayla"] = "Chatzos Halayla",
        ["GetSolarMidnight"] = "Chatzos Halayla Astronomical",
        ["GetCandleLighting"] = "Candle Lighting",
        ["GetZmanMolad"] = "Molad",
        ["GetMinchaGedolaGRAGreaterThan30"] = "Mincha Gedola GR\"A (At Least 30 Min)",
        ["GetTzaisAteretTorah"] = "Tzais Ateret Torah",
    };

    static readonly HashSet<string> Excluded = ["GetHashCode", "GetType"];

    public static IReadOnlyList<ZmanDef> All { get; } = Build();

    public static IReadOnlyDictionary<string, ZmanDef> ById { get; } = All.ToDictionary(z => z.Id);

    static List<ZmanDef> Build() =>
        typeof(ComprehensiveZmanimCalendar)
            .GetMethods(BindingFlags.Public | BindingFlags.Instance)
            .Where(m => m.Name.StartsWith("Get", StringComparison.Ordinal)
                        && m.GetParameters().Length == 0
                        && m.ReturnType == typeof(DateTimeOffset?)
                        && !Excluded.Contains(m.Name)
                        // The Kiddush Levana line under the date covers these, with the moon's phase.
                        && !m.Name.Contains("KidushLevana", StringComparison.Ordinal))
            .GroupBy(m => m.Name)
            .Select(g => g.First())
            .Select(m => new ZmanDef(m.Name, PrettyName(m.Name),
                m, m.GetCustomAttribute<ObsoleteAttribute>()?.Message))
            .Concat(ZemanehYosef.Zmanim)
            .ToList();

    // Splits "SofZmanShmaMGA72Minutes" into Sof|Zman|Shma|MGA|72|Minutes.
    [GeneratedRegex(@"(?<=[a-z])(?=[A-Z0-9])|(?<=[A-Z])(?=[0-9])|(?<=[0-9])(?=[A-Za-z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex WordBoundary();

    [GeneratedRegex(@"(\d+) Point (\d+)")]
    private static partial Regex PointNumber();

    public static string PrettyName(string methodName)
    {
        if (NameOverrides.TryGetValue(methodName, out var n)) return n;
        var s = methodName.StartsWith("Get") ? methodName[3..] : methodName;
        s = string.Join(' ', WordBoundary().Split(s));
        s = PointNumber().Replace(s, "$1.$2");
        s = s.Replace(" Degrees", "°") // degree sign, escaped so file encoding can't garble it
             .Replace("MGA", "MG\"A")
             .Replace("GRA", "GR\"A")
             .Replace(" To ", " to ")
             .Replace(" Before ", " before ")
             .Replace(" Between ", " between ");
        return s;
    }
}

public static class ZmanimService
{
    public static AstronomicalCalculator CreateCalculator(string name) => name switch
    {
        "SPA" => new SPACalculator(),
        "Meeus" => new MeeusCalculator(),
        _ => new NOAACalculator(),
    };

    public static DateOnly Today(LocationInfo loc) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(DateTimeOffset.Now, loc.GetTimeZone()).DateTime);

    public static ComprehensiveZmanimCalendar CreateCalendar(DateOnly date, LocationInfo loc, AppSettings s)
    {
        var geo = new GeoLocation(loc.DisplayName, loc.Latitude, loc.Longitude,
            Math.Max(0, loc.Elevation), loc.GetTimeZone());
        return new ComprehensiveZmanimCalendar(geo)
        {
            LocalDate = date,
            AstronomicalCalculator = CreateCalculator(s.Calculator),
            UseElevation = s.UseElevation,
            UseAstronomicalChatzos = s.UseAstronomicalChatzos,
            CandleLightingOffset = s.CandleLightingOffset,
        };
    }

    /// <summary>Sunset (elevation per settings) in the location's time zone: when the Hebrew date changes.</summary>
    public static DateTimeOffset? Sunset(DateOnly date, LocationInfo loc, AppSettings s)
    {
        try
        {
            return CreateCalendar(date, loc, s).GetSunset() is { } t ? TimeZoneInfo.ConvertTime(t, loc.GetTimeZone()) : null;
        }
        catch { return null; } // polar day/night
    }

    public static List<ZmanResult> Compute(DateOnly date, LocationInfo loc, AppSettings s, IEnumerable<ZmanDef> zmanim)
    {
        var cal = CreateCalendar(date, loc, s);
        var tz = loc.GetTimeZone();
        var list = new List<ZmanResult>();
        foreach (var z in zmanim)
        {
            DateTimeOffset? t = null;
            try
            {
                var zy = ZemanehYosef.Compute(z.Id, cal, date, s, out bool handled);
                var value = handled ? zy : z.Id == "GetCandleLighting" ? CandleLighting(cal, date, s) : z.Method!.Invoke(cal, null);
                if (value is DateTimeOffset dto)
                    t = TimeZoneInfo.ConvertTime(dto, tz);
            }
            catch { /* some zmanim cannot be calculated on some days or latitudes */ }
            list.Add(new ZmanResult(z, t));
        }
        return list;
    }

    /// <summary>
    /// Candle lighting on Erev Shabbos and Erev Yom Tov only, and never before plag hamincha.
    /// On Yom Tov before a second day, or Shabbos before Yom Tov, candles are lit after nightfall, so no time;
    /// on Yom Tov that is a Friday, Shabbos candles are still lit before sunset.
    /// </summary>
    static DateTimeOffset? CandleLighting(ComprehensiveZmanimCalendar cal, DateOnly date, AppSettings s)
    {
        var jc = new JewishCalendar(date) { InIsrael = s.InIsrael };
        if (!jc.HasCandleLighting() || (jc.IsAssurBemelacha() && date.DayOfWeek != DayOfWeek.Friday)) return null;
        var candles = cal.GetSeaLevelSunset()?.AddMinutes(-s.CandleLightingOffset);
        var plag = cal.GetPlagHaminchaGRA();
        return candles < plag ? plag : candles;
    }

    /// <summary>Zmanim of certain days only (Erev Pesach, the molad, Erev Shabbos): no time means not today, not "N/A".</summary>
    public static bool IsOccasional(ZmanDef z) =>
        z.Id.Contains("Chametz", StringComparison.Ordinal) || z.Id is "GetZmanMolad" or "GetCandleLighting" || ZemanehYosef.IsShabbosEnd(z.Id);

    /// <summary>The zmanim the user chose to show, sorted by time.</summary>
    public static List<ZmanResult> ComputeVisible(DateOnly date, LocationInfo loc, AppSettings s)
    {
        var defs = s.VisibleZmanim.Where(ZmanCatalog.ById.ContainsKey).Select(id => ZmanCatalog.ById[id]);
        return Compute(date, loc, s, defs)
            .Where(r => r.Time is not null || !IsOccasional(r.Def))
            .OrderBy(r => r.Time.HasValue ? 0 : 1)
            .ThenBy(r => r.Time)
            .ToList();
    }

    public static string FormatTime(DateTimeOffset? t, AppSettings s)
    {
        if (t is null) return Loc.T("N/A");
        var fmt = s.Use24Hour ? (s.ShowSeconds ? "H:mm:ss" : "H:mm") : (s.ShowSeconds ? "h:mm:ss tt" : "h:mm tt");
        var text = t.Value.ToString(fmt, System.Globalization.CultureInfo.InvariantCulture);
        // In Hebrew, a left-to-right mark keeps "4:31 PM" from showing as "PM 4:31".
        return Loc.IsHebrew ? "‎" + text : text;
    }

    public static string FormatCountdown(TimeSpan span)
    {
        if (span < TimeSpan.Zero) span = TimeSpan.Zero;
        if (span <= TimeSpan.FromMinutes(10))
        {
            var secs = (int)Math.Ceiling(span.TotalSeconds);
            return secs >= 60 ? Loc.F("in {0}m {1:00}s", secs / 60, secs % 60) : Loc.F("in {0}s", secs);
        }
        var totalMinutes = (int)Math.Ceiling(span.TotalMinutes);
        int h = totalMinutes / 60, m = totalMinutes % 60;
        return h > 0 ? Loc.F("in {0}h {1}m", h, m) : Loc.F("in {0} min", m);
    }

    /// <summary>
    /// The next Kiddush Levana moment from <paramref name="now"/>: the start of this month's window if it hasn't
    /// begun, its end while it is open, or next month's start once it has closed. Null when hidden in settings.
    /// </summary>
    public static KiddushLevanaInfo? NextKiddushLevana(LocationInfo loc, AppSettings s, DateTimeOffset now)
    {
        if (!s.ShowKiddushLevana) return null;
        bool seven = s.KiddushLevanaStart == KiddushLevanaStart.SevenDays;
        var tz = loc.GetTimeZone();
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, tz).DateTime);
        // Each Hebrew month gives its own window. Stepping 20 days at a time reaches the next month
        // within three steps without skipping one.
        for (int i = 0; i < 3; i++, day = day.AddDays(20))
        {
            var jc = new JewishCalendar(day);
            var start = seven ? jc.GetTchilasZmanKidushLevana7Days() : jc.GetTchilasZmanKidushLevana3Days();
            DateOnly? night = null;
            DateTimeOffset? end;
            switch (s.KiddushLevanaEnd)
            {
                case KiddushLevanaEnd.FifteenDays:
                    end = jc.GetSofZmanKidushLevana15Days();
                    break;
                case KiddushLevanaEnd.WholeNightOf15th:
                    // The night of the 15th starts on the evening of the 14th and lasts until dawn.
                    night = new JewishCalendar(jc.JewishYear, jc.JewishMonth, 14).LocalDate;
                    end = Dawn(night.Value.AddDays(1), loc, s);
                    break;
                default:
                    end = jc.GetSofZmanKidushLevanaBetweenMoldos();
                    break;
            }
            if (start is not { } st || end is not { } en || now >= en) continue;
            var molad = st - TimeSpan.FromDays(seven ? 7 : 3);
            // Is the moon still up at the start time? If it has already set, the start can't be used that night.
            DateTimeOffset? set = null, rise = null;
            if (!MoonCalc.IsUp(st, loc.Latitude, loc.Longitude))
            {
                set = MoonCalc.LastSet(st, loc.Latitude, loc.Longitude) is { } ms ? TimeZoneInfo.ConvertTime(ms, tz) : null;
                rise = MoonCalc.NextRise(st, loc.Latitude, loc.Longitude) is { } mr ? TimeZoneInfo.ConvertTime(mr, tz) : null;
            }
            return new KiddushLevanaInfo(now >= st, TimeZoneInfo.ConvertTime(st, tz), TimeZoneInfo.ConvertTime(en, tz), molad, night)
            {
                MoonSetBeforeStart = set,
                MoonRiseAfterStart = rise,
            };
        }
        return null;
    }

    /// <summary>Alos (16.1°) on that morning; sunrise, then 5 AM, where the sun doesn't go low enough.</summary>
    static DateTimeOffset Dawn(DateOnly date, LocationInfo loc, AppSettings s)
    {
        var cal = CreateCalendar(date, loc, s);
        try { if (cal.GetAlos16Point1Degrees() is { } a) return a; } catch { }
        try { if (cal.GetSeaLevelSunrise() is { } r) return r; } catch { }
        var tz = loc.GetTimeZone();
        var five = date.ToDateTime(new TimeOnly(5, 0));
        return new DateTimeOffset(five, tz.GetUtcOffset(five));
    }

    public static (string English, string Hebrew, string Extra) HebrewDate(DateOnly date, AppSettings s)
    {
        var jc = new JewishCalendar(date) { InIsrael = s.InIsrael };
        var en = CalendarNames.English;
        var he = CalendarNames.Hebrew;

        var f = CalendarNames.ForUi; // holidays, omer and parsha in the UI language and name style
        var extras = new List<string>();
        void Add(string? x) { if (!string.IsNullOrWhiteSpace(x) && !extras.Contains(x)) extras.Add(x); }
        Add(f.FormatYomTov(jc));
        // The Sunday after Shushan Purim on Shabbos, as the Zemaneh Yosef calendar shows it: Jerusalem's Purim seuda day.
        var yesterday = new JewishCalendar(date.AddDays(-1)) { InIsrael = s.InIsrael };
        if (yesterday.GetYomTovIndex() == JewishCalendar.ShushanPurim && date.DayOfWeek == DayOfWeek.Sunday) Add(Loc.T("Purim Meshulash"));
        Add(f.FormatRoshChodesh(jc));
        if (jc.GetDayOfOmer() > 0) Add(f.FormatOmer(jc));

        // This week's parsha (from the upcoming Shabbos).
        var shabbos = date.AddDays(((int)DayOfWeek.Saturday - (int)date.DayOfWeek + 7) % 7);
        var sjc = new JewishCalendar(shabbos) { InIsrael = s.InIsrael };
        var parsha = f.FormatParshah(sjc);
        if (!string.IsNullOrWhiteSpace(parsha)) Add(CalendarNames.Parsha(parsha));
        Add(f.FormatSpecialParshah(sjc));

        return (en.Format(jc), he.Format(jc), string.Join(" · ", extras));
    }
}
