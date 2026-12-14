using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using ZmanimTray.Models;

namespace ZmanimTray.Services;

/// <summary>
/// English/Hebrew UI text. English is the key: <see cref="T"/> returns the Hebrew text when the
/// app runs in Hebrew, and <see cref="Apply"/> translates a window's fixed XAML text the same way.
/// </summary>
public static class Loc
{
    static AppLanguage _choice = AppLanguage.System;

    /// <summary>Uses the setting, or the Windows display language when it is "Match Windows".</summary>
    public static void Init(AppLanguage choice) => _choice = choice;

    public static bool IsHebrew => _choice switch
    {
        AppLanguage.Hebrew => true,
        AppLanguage.English => false,
        _ => WindowsIsHebrew,
    };

    /// <summary>The user's Windows display language (Settings › Time &amp; language › Language).</summary>
    public static bool WindowsIsHebrew => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName is "he" or "iw";

    public static CultureInfo Culture => IsHebrew ? CultureInfo.GetCultureInfo("he-IL") : CultureInfo.CurrentCulture;

    public static FlowDirection Flow => IsHebrew ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;

    /// <summary>Language code for place-name lookups.</summary>
    public static string GeoLanguage => IsHebrew ? "he" : "en";

    public static string T(string english) =>
        IsHebrew && Hebrew.TryGetValue(english, out var he) ? he : english;

    public static string F(string englishFormat, params object?[] args) =>
        string.Format(Culture, T(englishFormat), args);

    /// <summary>Sets the window's direction and translates its fixed (not data-bound) text.</summary>
    public static void Apply(Window window)
    {
        window.FlowDirection = Flow;
        window.Language = System.Windows.Markup.XmlLanguage.GetLanguage(Culture.IetfLanguageTag);
        if (!IsHebrew) return;
        Walk(window);
    }

    static void Walk(DependencyObject o)
    {
        switch (o)
        {
            case Window w:
                w.Title = T(w.Title);
                break;
            case TextBlock tb when !IsBound(tb, TextBlock.TextProperty) && !string.IsNullOrEmpty(tb.Text):
                tb.Text = T(tb.Text);
                break;
        }
        if (o is HeaderedContentControl hc && hc.Header is string h && !IsBound(hc, HeaderedContentControl.HeaderProperty))
            hc.Header = T(h);
        if (o is ContentControl cc && cc.Content is string c && !IsBound(cc, ContentControl.ContentProperty))
            cc.Content = T(c);
        if (o is FrameworkElement fe && fe.ToolTip is string tip && !IsBound(fe, FrameworkElement.ToolTipProperty))
            fe.ToolTip = T(tip);

        foreach (var child in LogicalTreeHelper.GetChildren(o))
            if (child is DependencyObject d) Walk(d);
    }

    static bool IsBound(DependencyObject o, DependencyProperty p) => BindingOperations.GetBindingExpressionBase(o, p) is not null;

    static readonly Dictionary<string, string> Hebrew = new()
    {
        // ---- Popup ----
        ["TODAY"] = "היום",
        ["TOMORROW"] = "מחר",
        ["YESTERDAY"] = "אתמול",
        ["NEXT"] = "הזמן הבא",
        ["Tomorrow "] = "מחר ",
        ["Previous day"] = "היום הקודם",
        ["Back to today"] = "חזרה להיום",
        ["Next day"] = "היום הבא",
        ["Change location"] = "שינוי מיקום",
        ["Waiting for a location. Turn on location services or choose a location in Settings."] =
            "ממתין למיקום. הפעילו את שירותי המיקום או בחרו מיקום בהגדרות.",
        ["Refresh location"] = "רענון מיקום",
        ["Settings"] = "הגדרות",
        ["Locating…"] = "מאתר מיקום…",
        ["Choose a location"] = "בחירת מיקום",
        ["Using this device's location · click to change"] = "מיקום המכשיר · לחצו לשינוי",
        ["Chosen location · click to change"] = "מיקום שנבחר · לחצו לשינוי",
        ["Getting location…"] = "מקבל מיקום…",
        ["Refreshing…"] = "מרענן…",
        ["Reminder {0} min before"] = "תזכורת {0} דק' לפני",
        ["After sunset ({0}), so the Hebrew date is already the next day."] =
            "אחרי השקיעה ({0}), ולכן התאריך העברי כבר של היום הבא.",
        ["N/A"] = "אין",
        ["in {0}h {1}m"] = "בעוד {0} שע' {1} דק'",
        ["in {0} min"] = "בעוד {0} דק'",
        ["in {0}m {1:00}s"] = "בעוד {0}:{1:00} דק'",
        ["in {0}s"] = "בעוד {0} שנ'",
        ["Parshas {0}"] = "פרשת {0}",
        ["Parshat {0}"] = "פרשת {0}",
        ["Birkat Levana from {0}"] = "ברכת הלבנה החל מ{0}",
        ["Birkat Levana until {0}"] = "ברכת הלבנה עד {0}",
        ["Birkat Levana this month: from {0} until {1}."] = "ברכת הלבנה החודש: מ{0} עד {1}.",
        ["Birkat Levana through the night of {0}"] = "ברכת הלבנה עד סוף הלילה של {0}",
        ["Kiddush Levana from {0}"] = "קידוש לבנה החל מ{0}",
        ["Kiddush Levana until {0}"] = "קידוש לבנה עד {0}",
        ["in {0} days"] = "בעוד {0} ימים",
        ["{0} days left"] = "נותרו {0} ימים",
        ["Kiddush Levana this month: from {0} until {1}."] = "קידוש לבנה החודש: מ{0} עד {1}.",
        ["the night of {0}"] = "סוף הלילה של {0}",
        ["(moon set {0})"] = "(הירח שקע ב-{0})",
        ["The moon has already set by then ({0}). It rises again at {1}."] = "בשעה זו הירח כבר שקע ({0}). הוא זורח שוב ב{1}.",
        ["The moon has already set by then ({0})."] = "בשעה זו הירח כבר שקע ({0}).",
        ["Kiddush Levana through the night of {0}"] = "קידוש לבנה עד סוף הלילה של {0}",
        ["3 days after the molad"] = "3 ימים אחרי המולד",
        ["7 days after the molad"] = "7 ימים אחרי המולד",
        ["Halfway to the next molad"] = "חצי הזמן שבין מולד למולד",
        ["15 days after the molad"] = "15 יום אחרי המולד",
        ["The whole night of the 15th (Rabbi Ovadia Yosef)"] = "כל ליל ט״ו (הרב עובדיה יוסף)",

        // ---- Date picker ----
        ["Choose a date"] = "בחירת תאריך",
        ["Gregorian"] = "לועזי",
        ["Hebrew"] = "עברי",
        ["Today"] = "היום",
        ["Previous month"] = "החודש הקודם",
        ["Next month"] = "החודש הבא",

        // ---- App / tray / notifications ----
        ["Zmanim"] = "זמנים",
        ["Show zmanim"] = "הצגת הזמנים",
        ["Settings…"] = "הגדרות…",
        ["Exit"] = "יציאה",
        ["Next: {0} {1}"] = "הבא: {0} {1}",
        ["Zmanim · {0}"] = "זמנים · {0}",
        ["Zmanim is running"] = "זמנים פועל",
        ["Click the sun icon in the notification area to see today's zmanim. Right-click it for settings."] =
            "לחצו על סמל השמש באזור ההודעות כדי לראות את זמני היום. לחיצה ימנית פותחת את ההגדרות.",
        ["Updated {0}"] = "עודכן ב-{0}",
        ["Couldn't get your location right now."] = "לא ניתן לקבל את המיקום כרגע.",
        ["{0} Using the last known location."] = "{0} משתמש במיקום האחרון הידוע.",
        ["Choose a location in Settings."] = "בחרו מיקום בהגדרות.",
        ["{0} is in {1} minutes, at {2}."] = "{0} בעוד {1} דקות, ב-{2}.",
        ["{0} is in 1 minute, at {1}."] = "{0} בעוד דקה, ב-{1}.",
        ["{0} is now ({1})."] = "{0} עכשיו ({1}).",
        ["{0} is in 15 minutes (this is a test)."] = "{0} בעוד 15 דקות (זו התראת בדיקה).",
        ["Location access is off. Turn on Location (and \"Let desktop apps access your location\") in Windows Settings › Privacy & security › Location, or choose a location in Settings."] =
            "הגישה למיקום כבויה. הפעילו את המיקום (ואת \"אפשר לאפליקציות שולחן עבודה לגשת למיקום שלך\") בהגדרות Windows › פרטיות ואבטחה › מיקום, או בחרו מיקום בהגדרות.",

        // ---- Settings: window and Zmanim tab ----
        ["Zmanim Settings"] = "הגדרות זמנים",
        ["Check the zmanim to show in the popup. Tap the bell to get a reminder, and set how many minutes before. Times shown are for today."] =
            "סמנו את הזמנים שיוצגו בחלון. לחצו על הפעמון כדי לקבל תזכורת, וקבעו כמה דקות לפני. השעות המוצגות הן של היום.",
        ["Selected only"] = "רק הנבחרים",
        ["Reset"] = "איפוס",
        ["Restore the default zmanim and reminders"] = "החזרת הזמנים והתזכורות של ברירת המחדל",
        ["Minutes before"] = "דקות לפני",
        ["min"] = "דק'",
        ["Lechumra only"] = "לחומרא בלבד",

        // ---- Settings: Location tab ----
        ["Location"] = "מיקום",
        ["Use this device's location"] = "שימוש במיקום של המכשיר",
        ["Uses Windows location services and updates every 30 minutes."] = "משתמש בשירותי המיקום של Windows ומתעדכן כל 30 דקות.",
        ["Not located yet."] = "המיקום עדיין לא אותר.",
        ["Locate now"] = "איתור עכשיו",
        ["Search for a city. Zmanim stay fixed to that place."] = "חפשו עיר. הזמנים יישארו קבועים למקום הזה.",
        ["Search"] = "חיפוש",
        ["Advanced: enter coordinates"] = "מתקדם: הזנת קואורדינטות",
        ["Set the exact latitude, longitude, elevation and time zone."] = "קבעו קו רוחב, קו אורך, גובה ואזור זמן מדויקים.",
        ["Name"] = "שם",
        ["Latitude (north is +)"] = "קו רוחב (צפון הוא +)",
        ["Longitude (east is +)"] = "קו אורך (מזרח הוא +)",
        ["Elevation (meters)"] = "גובה (מטרים)",
        ["Time zone"] = "אזור זמן",
        ["Copy current location"] = "העתקת המיקום הנוכחי",
        ["Last location: {0} ({1:0.####}, {2:0.####}, {3:0} m)"] = "מיקום אחרון: {0} ({1:0.####}, {2:0.####}, {3:0} מ')",
        ["Getting your location…"] = "מקבל את המיקום שלך…",
        ["Couldn't get your location: {0}"] = "לא ניתן לקבל את המיקום: {0}",
        ["No location chosen yet."] = "עדיין לא נבחר מיקום.",
        ["Selected: {0} ({1:0.####}, {2:0.####}, {3:0} m, {4})"] = "נבחר: {0} ({1:0.####}, {2:0.####}, {3:0} מ', {4})",
        ["Searching…"] = "מחפש…",
        ["No places found. Try a different spelling, or enter coordinates below."] = "לא נמצאו מקומות. נסו איות אחר, או הזינו קואורדינטות למטה.",
        ["Pick a place:"] = "בחרו מקום:",
        ["Search failed (are you online?): {0}"] = "החיפוש נכשל (האם יש חיבור לאינטרנט?): {0}",
        ["Latitude must be between -90 and 90."] = "קו הרוחב צריך להיות בין 90- ל-90.",
        ["Longitude must be between -180 and 180."] = "קו האורך צריך להיות בין 180- ל-180.",
        ["Elevation must be in meters (0 to 9000)."] = "הגובה צריך להיות במטרים (0 עד 9000).",
        ["Pick a time zone."] = "בחרו אזור זמן.",
        ["Search for a place and pick it from the list."] = "חפשו מקום ובחרו אותו מהרשימה.",

        // ---- Settings: Reminders tab ----
        ["Reminders"] = "תזכורות",
        ["Zmanim reminders"] = "תזכורות זמנים",
        ["Show a Windows notification before the zmanim you picked."] = "הצגת התראה של Windows לפני הזמנים שבחרתם.",
        ["Default time before"] = "זמן ברירת מחדל לפני",
        ["Used when you turn on a new reminder. You can set each zman separately."] = "משמש כשמפעילים תזכורת חדשה. אפשר לקבוע לכל זמן בנפרד.",
        ["minutes before"] = "דקות לפני",
        ["Apply to all reminders"] = "החלה על כל התזכורות",
        ["Your reminders"] = "התזכורות שלך",
        ["Edit in Zmanim tab"] = "עריכה בכרטיסיית זמנים",
        ["Send a test notification"] = "שליחת התראת בדיקה",
        ["If notifications don't appear, check that notifications are on for this app in Windows Settings › System › Notifications, and that Do Not Disturb is off."] =
            "אם ההתראות לא מופיעות, ודאו שההתראות מופעלות לאפליקציה הזו בהגדרות Windows › מערכת › הודעות, ושמצב \"נא לא להפריע\" כבוי.",
        ["No reminders yet. Turn on the bell next to a zman in the Zmanim tab."] = "אין עדיין תזכורות. הפעילו את הפעמון ליד זמן בכרטיסיית זמנים.",
        ["• {0}: {1} min before"] = "• {0}: {1} דק' לפני",

        // ---- Settings: General tab ----
        ["General"] = "כללי",
        ["Appearance"] = "מראה",
        ["Match Windows"] = "כמו ב-Windows",
        ["Light"] = "בהיר",
        ["Dark"] = "כהה",
        ["Language"] = "שפה",
        ["Applies after you save."] = "ייכנס לתוקף אחרי השמירה.",
        ["Time format"] = "תבנית שעה",
        ["24-hour clock"] = "שעון 24 שעות",
        ["Show seconds"] = "הצגת שניות",
        ["Calendar"] = "לוח שנה",
        ["In Israel"] = "בארץ ישראל",
        ["Purim Meshulash"] = "פורים משולש",
        ["Use the Israel holiday and parsha schedule."] = "שימוש בלוח החגים והפרשות של ארץ ישראל.",
        ["Startup"] = "הפעלה",
        ["Start with Windows"] = "הפעלה עם Windows",
        ["Runs quietly in the notification area when you sign in, so reminders keep working. If you turned Zmanim off under Windows Settings › Apps › Startup, turn it back on there."] =
            "פועל בשקט באזור ההודעות כשנכנסים למחשב, כדי שהתזכורות ימשיכו לעבוד. אם כיביתם את זמנים בהגדרות Windows › אפליקציות › הפעלה, הפעילו אותו שם מחדש.",

        // ---- Settings: Advanced tab ----
        ["Advanced"] = "מתקדם",
        ["Calculation"] = "חישוב",
        ["Astronomical calculator"] = "מחשבון אסטרונומי",
        ["NOAA (default)"] = "NOAA (ברירת מחדל)",
        ["SPA (Solar Position Algorithm)"] = "SPA (אלגוריתם מיקום השמש)",
        ["Use elevation"] = "שימוש בגובה",
        ["Adjusts sunrise/sunset-based zmanim for the location's height. Sea-level sunrise and sunset are not affected."] =
            "מתאים לגובה המקום את הזמנים שתלויים בזריחה ובשקיעה. הנץ ושקיעה במישור לא מושפעים.",
        ["Astronomical chatzos"] = "חצות אסטרונומי",
        ["Calculate \"Chatzos Hayom\" as the sun's transit instead of the midpoint of sunrise and sunset."] =
            "חישוב חצות היום לפי מעבר השמש בנקודה הגבוהה ביותר, במקום אמצע הזמן שבין הזריחה לשקיעה.",
        ["Candle lighting"] = "הדלקת נרות",
        ["minutes before sunset"] = "דקות לפני השקיעה",
        ["Zemaneh Yosef"] = "זמני יוסף",
        ["Amudei Horaah calculations"] = "חישובי עמודי הוראה",
        ["Adjusts the 72 zmaniyot zmanim, misheyakir, plag Yalkut Yosef and tzais 13.5 and 20 zmaniyot for the distance from the equator, as the Amudei Horaah calendar does."] = "מתאים את זמני 72 הדקות הזמניות, משיכיר, פלג המנחה לפי ילקוט יוסף וצאת הכוכבים 13.5 ו־20 דקות זמניות למרחק מקו המשווה, כמו בלוח עמודי הוראה.",
        ["Tzais Shabbos"] = "צאת השבת",
        ["minutes after sunset"] = "דקות אחרי השקיעה",
        ["Not for the end of Shabbos"] = "לא לצאת השבת",
        ["Do NOT use Tzais 13.5 Zmanis for the end of Shabbos or Yom Tov. It is the earliest nightfall, for the end of the day during the week. For Motzei Shabbos and Yom Tov, use \"Tzais Shabbos\" or \"Tzais Shabbos Amudei Horaah\"."] = "אין להשתמש בצאת הכוכבים 13.5 דקות זמניות לצאת השבת או יום טוב. זהו צאת הכוכבים המוקדם ביותר, לסוף היום בימות החול. למוצאי שבת ויום טוב השתמשו ב\"צאת השבת\" או ב\"צאת השבת עמודי הוראה\".",
        ["Kiddush Levana"] = "קידוש לבנה",
        ["Daf Yomi"] = "דף יומי",
        ["About {0}"] = "הסבר על {0}",
        ["Daf Yomi: {0}"] = "דף יומי: {0}",
        ["The day's daf in the Daf Yomi Bavli cycle."] = "הדף של היום במחזור הדף היומי בבבלי.",
        ["Show under the date"] = "הצגה מתחת לתאריך",
        ["When it can next be said, or until when it can still be said."] = "מתי אפשר לומר אותו בפעם הבאה, או עד מתי עוד אפשר.",
        ["Starts"] = "תחילה",
        ["Ends"] = "סוף",
        ["Zman names"] = "שמות הזמנים",
        ["Ashkenazi"] = "אשכנזי",
        ["Sephardi"] = "ספרדי",
        ["About"] = "אודות",
        ["Calculations by Kosher.Zmanim {0} ({1} zmanim available). Zmanim are calculated, not a psak; check with your rav."] =
            "החישובים של Kosher.Zmanim {0} ({1} זמנים זמינים). הזמנים מחושבים ואינם פסק הלכה; התייעצו עם הרב.",
        ["Version {0}"] = "גרסה {0}",
        ["Made by Elyahu Jacobi"] = "פותח על ידי Elyahu Jacobi",
        ["Every zman in this app is calculated by Kosher.Zmanim, Elyahu Jacobi's .NET port of the KosherJava zmanim library."] =
            "כל הזמנים באפליקציה מחושבים על ידי Kosher.Zmanim, ההסבה של Elyahu Jacobi לספריית הזמנים KosherJava.",
        ["Zmanim Tray Widget on GitHub"] = "Zmanim Tray Widget ב-GitHub",
        ["Kosher.Zmanim.NET on GitHub"] = "Kosher.Zmanim.NET ב-GitHub",
        ["With thanks to"] = "תודות",
        ["Author of KosherJava, the zmanim library that Kosher.Zmanim is ported from. This app would not exist without his years of work on it."] =
            "מחבר KosherJava, ספריית הזמנים ש-Kosher.Zmanim הוסבה ממנה. בלי שנות עבודתו עליה, האפליקציה הזו לא הייתה קיימת.",
        ["KosherJava on GitHub"] = "KosherJava ב-GitHub",
        ["Moonrise and moonset for Kiddush Levana are based on his SunCalc library (BSD 2-Clause license)."] =
            "זמני זריחת הירח ושקיעתו לקידוש לבנה מבוססים על ספריית SunCalc שלו (רישיון BSD 2-Clause).",
        ["SunCalc on GitHub"] = "SunCalc ב-GitHub",
        ["Feedback"] = "משוב",
        ["Found a problem or have an idea? Open an issue on GitHub. If you like the app, a review in the Microsoft Store helps others find it."] =
            "מצאתם בעיה או יש לכם רעיון? פתחו Issue ב-GitHub. אם האפליקציה מוצאת חן בעיניכם, ביקורת ב-Microsoft Store עוזרת לאחרים למצוא אותה.",
        ["Report a problem or suggest a feature"] = "דיווח על בעיה או הצעת תכונה",
        ["Rate in the Microsoft Store"] = "דרגו ב-Microsoft Store",
        ["Good to know"] = "כדאי לדעת",
        ["No accounts, ads or tracking. Your settings stay on this computer; the privacy policy lists the few times the app goes online."] =
            "אין חשבונות, פרסומות או מעקב. ההגדרות נשמרות במחשב הזה; מדיניות הפרטיות מפרטת את המקרים הספורים שבהם האפליקציה מתחברת לרשת.",
        ["Free and open source under the GNU LGPL 2.1."] = "חינמית וקוד פתוח לפי רישיון GNU LGPL 2.1.",
        ["Privacy policy"] = "מדיניות פרטיות",
        ["License"] = "רישיון",
        ["Cancel"] = "ביטול",
        ["Save"] = "שמירה",
    };
}
