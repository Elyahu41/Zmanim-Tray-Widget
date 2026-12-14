using System.Text.RegularExpressions;

namespace ZmanimTray.Services;

/// <summary>
/// Sephardi forms of the zman names, following the Rabbi Ovadiah Yosef Calendar app:
/// "Sof Zman Shma MG"A" becomes "Sof Zeman Shema MG"A", "Tzais" becomes "Tzet", "Sunset" becomes "Sheqi'a".
/// Works on the Ashkenazi English and Hebrew names, longest phrases first.
/// </summary>
public static class SephardiZmanNames
{
    static readonly (string From, string To)[] English =
    [
        ("Plag Hamincha", "Pelag Ha'Minḥa"),
        ("Plag", "Pelag"),
        ("Mincha", "Minḥa"),
        ("Chatzos Hayom", "Ḥatzot"),
        ("Chatzos Halayla", "Ḥatzot Ha'Layla"),
        ("Chatzos", "Ḥatzot"),
        ("Achilas Chametz", "Akhilat Ḥametz"),
        ("Chametz", "Ḥametz"),
        ("Zman", "Zeman"),
        ("Zmanis", "Zemaniyot"),
        ("Shma", "Shema"),
        ("Tfila", "Tefila"),
        ("Tzais", "Tzet"),
        ("Shabbos", "Shabbat"),
        ("Rabbeinu Tam", "Rabbenu Tam"),
        ("Alos", "Alot"),
        ("Bain Hashmashos", "Ben Ha'Shemashot"),
        ("Sunrise", "Ha'Netz"),
        ("Sunset", "Sheqi'a"),
        ("Sea Level", "Mishor"),
        ("Tchilas", "Teḥilat"),
        ("Kidush Levana", "Birkat Levana"),
        ("Moldos", "Moladot"),
        ("Teshuvos Vehanhagos", "Teshuvot Ve'Hanhagot"),
        ("Baal Hatanya", "Ba'al Ha'Tanya"),
        ("Samuch", "Samukh"),
        ("Ben Ish Chai", "Ben Ish Ḥai"),
        ("Chai", "Ḥai"),
        ("Hayom", "Ha'Yom"),
    ];

    static readonly (string From, string To)[] Hebrew =
    [
        ("סוף זמן ק״ש", "סוף זמן שמע"),
        ("הנץ החמה", "הנץ"),
        ("חצות היום", "חצות"),
        ("קידוש לבנה", "ברכת הלבנה"),
    ];

    static readonly Regex EnglishPattern = Build(English);
    static readonly Regex HebrewPattern = Build(Hebrew);
    static readonly Dictionary<string, string> EnglishMap = English.ToDictionary(p => p.From, p => p.To);
    static readonly Dictionary<string, string> HebrewMap = Hebrew.ToDictionary(p => p.From, p => p.To);

    // One pass, longest phrase first, so a replaced word is never replaced again.
    static Regex Build((string From, string To)[] pairs) => new(
        @"(?<![\p{L}'])(?:" + string.Join("|", pairs.Select(p => p.From).OrderByDescending(f => f.Length).Select(Regex.Escape))
        + @")(?![\p{L}'])");

    public static string FromEnglish(string ashkenazi) => EnglishPattern.Replace(ashkenazi, m => EnglishMap[m.Value]);
    public static string FromHebrew(string ashkenazi) => HebrewPattern.Replace(ashkenazi, m => HebrewMap[m.Value]);
}
