#nullable disable
using System.Text.RegularExpressions;

namespace ZmanimTray.Services
{
    /// <summary>
    /// Builds a Hebrew zman name from its English name ("Sof Zman Shma MG"A 72 Minutes" →
    /// "סוף זמן ק״ש מג״א 72 דקות"). Phrases are replaced longest first; numbers and degrees stay.
    /// </summary>
    public static class HebrewZmanNames
    {
        // Order matters: longer phrases before the words they contain.
        static readonly string[][] Phrases =
        {
            new[] { "Chatzos Hayom Astronomical", "חצות היום אסטרונומי" },
            new[] { "Chatzos Halayla Astronomical", "חצות הלילה אסטרונומי" },
            new[] { "Sunrise (Sea Level)", "הנץ החמה (מישור)" },
            new[] { "Sunset (Sea Level)", "שקיעה (מישור)" },
            new[] { "Sunrise (Elevation)", "הנץ החמה (לפי גובה)" },
            new[] { "Sunset (Elevation)", "שקיעה (לפי גובה)" },
            new[] { "Sunrise Based On Elevation Setting", "הנץ החמה (לפי הגדרת הגובה)" },
            new[] { "Sunset Based On Elevation Setting", "שקיעה (לפי הגדרת הגובה)" },
            new[] { "(Half Day)", "(חצי היום)" },
            new[] { "(Fixed Local)", "(מקומי קבוע)" },
            new[] { "(At Least 30 Min)", "(לפחות 30 דק׳)" },
            new[] { "Candle Lighting", "הדלקת נרות" },
            new[] { "Molad", "מולד" },
            new[] { "Midnight Tonight", "חצות הלילה (הלילה)" },
            new[] { "Midnight Last Night", "חצות הלילה (אמש)" },
            new[] { "Begin Astronomical Twilight", "תחילת דמדומים אסטרונומיים" },
            new[] { "End Astronomical Twilight", "סוף דמדומים אסטרונומיים" },
            new[] { "Begin Nautical Twilight", "תחילת דמדומים ימיים" },
            new[] { "End Nautical Twilight", "סוף דמדומים ימיים" },
            new[] { "Begin Civil Twilight", "תחילת דמדומים אזרחיים" },
            new[] { "End Civil Twilight", "סוף דמדומים אזרחיים" },
            new[] { "Start Of Day", "תחילת היום" },
            new[] { "Sof Zman Shma", "סוף זמן ק״ש" },
            new[] { "Sof Zman Tfila", "סוף זמן תפילה" },
            new[] { "Sof Zman Achilas Chametz", "סוף זמן אכילת חמץ" },
            new[] { "Sof Zman Biur Chametz", "סוף זמן ביעור חמץ" },
            new[] { "Sof Zman Kidush Levana", "סוף זמן קידוש לבנה" },
            new[] { "Tchilas Zman Kidush Levana", "תחילת זמן קידוש לבנה" },
            new[] { "between Moldos", "בין המולדות" },
            new[] { "Bain Hashmashos", "בין השמשות" },
            new[] { "Samuch Le Mincha Ketana", "סמוך למנחה קטנה" },
            new[] { "Mincha Gedola", "מנחה גדולה" },
            new[] { "Mincha Ketana", "מנחה קטנה" },
            new[] { "Plag Hamincha", "פלג המנחה" },
            new[] { "Plag", "פלג המנחה" },
            new[] { "Shaah Zmanis", "שעה זמנית" },
            new[] { "Temporal Hour", "שעה זמנית" },
            new[] { "Minutes Zmanis", "דקות זמניות" },
            new[] { "Zmanis", "דקות זמניות" },
            new[] { "Tzais Shabbos", "צאת השבת" },
            new[] { "Tzais Rabbeinu Tam", "צאת הכוכבים רבנו תם" },
            new[] { "Amudei Horaah", "עמודי הוראה" },
            new[] { "Yalkut Yosef", "ילקוט יוסף" },
            new[] { "Tzais Geonim", "צאת הכוכבים גאונים" },
            new[] { "Tzais", "צאת הכוכבים" },
            new[] { "Alos", "עלות השחר" },
            new[] { "Misheyakir", "משיכיר" },
            new[] { "Fixed Local Chatzos", "חצות מקומי קבוע" },
            new[] { "Chatzos Hayom", "חצות היום" },
            new[] { "Chatzos Halayla", "חצות הלילה" },
            new[] { "Chatzos", "חצות" },
            new[] { "Baal Hatanya", "בעל התניא" },
            new[] { "Ateret Torah", "עטרת תורה" },
            new[] { "Ahavat Shalom", "אהבת שלום" },
            new[] { "Ben Ish Chai", "בן איש חי" },
            new[] { "Teshuvos Vehanhagos", "תשובות והנהגות" },
            new[] { "Yereim", "יראים" },
            new[] { "Geonim", "גאונים" },
            new[] { "RT", "ר״ת" },
            new[] { "MG\"A", "מג״א" },
            new[] { "GR\"A", "גר״א" },
            new[] { "Sunrise", "הנץ החמה" },
            new[] { "Sunset", "שקיעה" },
            new[] { "Stars", "כוכבים" },
            new[] { "Hours before", "שעות לפני" },
            new[] { "Minutes before", "דקות לפני" },
            new[] { "before", "לפני" },
            new[] { "Minutes", "דקות" },
            new[] { "Days", "ימים" },
            new[] { "to", "עד" },
        };

        static Regex[] _patterns;

        public static string Translate(string english)
        {
            if (_patterns == null)
            {
                var p = new Regex[Phrases.Length];
                for (int i = 0; i < Phrases.Length; i++)
                    p[i] = new Regex(@"(?<![\p{L}""])" + Regex.Escape(Phrases[i][0]) + @"(?![\p{L}""])");
                _patterns = p;
            }

            var s = english;
            // "Polar Sunrise Ben Ish Chai" → "... (קוטבי)": the qualifier reads better at the end.
            bool polar = s.StartsWith("Polar ");
            if (polar) s = s.Substring(6);

            for (int i = 0; i < Phrases.Length; i++)
                s = _patterns[i].Replace(s, Phrases[i][1]);

            if (polar) s += " (קוטבי)";
            // Keep "16.1°" in that order inside right-to-left text (left-to-right marks around it).
            return Regex.Replace(s, @"\d+(?:\.\d+)?°", "‎$0‎");
        }
    }
}
