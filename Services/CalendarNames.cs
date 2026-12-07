using Kosher.Zmanim.HebrewCalendar;

namespace ZmanimTray.Services;

/// <summary>
/// Hebrew date formatters that follow the zman-name style: with Sephardi names, English month names use
/// Sephardi spelling ("Tevet", "Tishri", "Shabbat") instead of the library's Ashkenazi defaults ("Teves",
/// "Tishrei", "Shabbos"). Hebrew text is the same in both styles.
/// </summary>
public static class CalendarNames
{
    static HebrewDateFormatter? _ashkenazi, _sephardi, _hebrew;

    /// <summary>The English (transliterated) formatter for the current name style.</summary>
    public static HebrewDateFormatter English =>
        ZmanDef.Sephardi ? _sephardi ??= CreateSephardi() : _ashkenazi ??= new HebrewDateFormatter();

    public static HebrewDateFormatter Hebrew => _hebrew ??= new HebrewDateFormatter { IsHebrewFormat = true };

    /// <summary>The formatter for the UI language and name style.</summary>
    public static HebrewDateFormatter ForUi => Loc.IsHebrew ? Hebrew : English;

    /// <summary>
    /// "Kiddush Levana …" UI strings in the current style: "Birkat Levana …" with Sephardi names.
    /// Pass the English format; it is then translated as usual.
    /// </summary>
    public static string Levana(string englishFormat, params object?[] args) =>
        Loc.F(ZmanDef.Sephardi ? englishFormat.Replace("Kiddush Levana", "Birkat Levana") : englishFormat, args);

    /// <summary>
    /// The day's Daf Yomi Bavli: "Berachos 5", "Berakhot 5" with Sephardi names, or "ברכות ה׳" in Hebrew.
    /// Null before the first cycle (1923).
    /// </summary>
    public static string? DafYomi(DateOnly date)
    {
        Daf daf;
        try { daf = new JewishCalendar(date.ToDateTime(TimeOnly.MinValue)).GetDafYomiBavli(); }
        catch (ArgumentException) { return null; }
        if (Loc.IsHebrew) return Hebrew.FormatDafYomiBavli(daf);
        if (!ZmanDef.Sephardi) return English.FormatDafYomiBavli(daf);
        return SephardiMasechtos[daf.MasechtaNumber] + " " + daf.DafNumber;
    }

    static readonly string[] SephardiMasechtos =
    [
        "Berakhot", "Shabbat", "Eruvin", "Pesaḥim", "Shekalim", "Yoma", "Sukka", "Beitza", "Rosh Hashana", "Taanit",
        "Megilla", "Moed Katan", "Ḥagiga", "Yevamot", "Ketubot", "Nedarim", "Nazir", "Sota", "Gittin", "Kiddushin",
        "Bava Kamma", "Bava Metzia", "Bava Batra", "Sanhedrin", "Makkot", "Shevuot", "Avoda Zara", "Horayot", "Zevaḥim",
        "Menaḥot", "Ḥullin", "Bekhorot", "Arakhin", "Temura", "Keritot", "Me'ila", "Kinnim", "Tamid", "Middot", "Nidda",
    ];

    /// <summary>"Parshas {0}", or "Parshat {0}" with Sephardi names.</summary>
    public static string Parsha(string name) => Loc.F(ZmanDef.Sephardi ? "Parshat {0}" : "Parshas {0}", name);

    static HebrewDateFormatter CreateSephardi()
    {
        var f = new HebrewDateFormatter
        {
            TransliteratedShabbosDayOfWeek = "Shabbat",
            TransliteratedMonthList =
            [
                "Nisan", "Iyar", "Sivan", "Tamuz", "Av", "Elul", "Tishri", "Ḥeshvan", "Kislev", "Tevet", "Shevat",
                "Adar", "Adar II", "Adar I",
            ],
        };
        // Holidays in Sephardi spelling, with ח written Ḥ as in the zman names (Ḥanukka, Sukkot, Tenth of Tevet).
        // Parsha names keep the library's spelling.
        f.TransliteratedHolidayList = f.TransliteratedHolidayList.Select(h =>
        {
            foreach (var (from, to) in Holidays) h = h.Replace(from, to);
            return h;
        }).ToArray();
        return f;
    }

    static readonly (string From, string To)[] Holidays =
    [
        ("Chol Hamoed", "Ḥol Ha'Moed"),
        ("Pesach", "Pesaḥ"),
        ("Chanukah", "Ḥanukka"),
        ("Rosh Chodesh", "Rosh Ḥodesh"),
        ("Isru Chag", "Isru Ḥag"),
        ("Shavuos", "Shavuot"),
        ("Tammuz", "Tamuz"),
        ("Tishah B'Av", "Tisha Be'Av"),
        ("Tu B'Av", "Tu Be'Av"),
        ("Gedalyah", "Gedalia"),
        ("Succos", "Sukkot"),
        ("Shemini Atzeres", "Shemini Atzeret"),
        ("Simchas Torah", "Simḥat Torah"),
        ("Teves", "Tevet"),
        ("Tu B'Shvat", "Tu Bishvat"),
        ("Lag B'Omer", "Lag Ba'Omer"),
    ];
}
