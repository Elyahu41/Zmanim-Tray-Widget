# Microsoft Store listing

Everything to paste into Partner Center, in the order the submission pages ask for it.
Screenshots are in `screenshots\` (1920×1080 PNG). To make them again after changing the app, run
`Store\make-screenshots.ps1` during the daytime.

Store logos are in `logos\`, for **Store listings › Store logos**:
- `boxart-1x1-2160.png`: 1:1 box art
- `poster-2x3-1440x2160.png`: 2:3 poster art
- `tile-1x1-300.png`: 1:1 app tile icon

The app's own logos (Start, taskbar, Store page icon) are inside the MSIX already. All of them come from
`Packaging\make-icons.ps1`.

---

## Properties

| Field | Value |
|---|---|
| Category | Lifestyle (subcategory: none). Utilities & tools also fits. |
| Privacy policy URL | https://github.com/Elyahu41/Zmanim-Tray-Widget/blob/main/PRIVACY.md |
| Website | https://github.com/Elyahu41/Zmanim-Tray-Widget |
| Support contact | https://github.com/Elyahu41/Zmanim-Tray-Widget/issues |
| System requirements | Windows 10 version 1809 or later, x64 |

## Age ratings questionnaire

Answer **No** to every content question (violence, sexuality, gambling, purchases, user-generated
content, chat). If it asks whether the app shares the user's location with other users: **No**.
The expected result is a rating for all ages (IARC 3+ / Everyone).

## Submission options › restricted capabilities

`runFullTrust` needs a reason. Paste:

> Zmanim is a WPF desktop app packaged with MSIX. It runs as a full-trust app in the Windows
> notification area (system tray), where it shows the day's zmanim (halachic times) in a popup and
> shows reminder notifications before chosen zmanim.

---

## Store listing: English (en-us)

### Product name
Zmanim Tray Widget

### Description

Zmanim puts the day's zmanim (halachic times) in the Windows notification area. Click the sun icon to see today's zmanim, the next one coming up with a countdown, and the Hebrew date. Click away and it's gone.

Choose exactly which zmanim you want from every zman in the comprehensive zmanim calendar: alos, misheyakir, sunrise, sof zman krias shema and tefillah (MG"A and GR"A), chatzos, mincha gedola and ketana, plag hamincha, sunset, tzais and many more. They're listed in order, and you can step through the days with the arrows.

Set a reminder for any zman and choose how many minutes before. A Windows notification lets you know, even when the popup is closed.

Zmanim can use this device's location and update every 30 minutes, or you can search for a city, or enter exact coordinates, elevation and time zone.

• Hebrew date, holidays, Chanukah and Omer count, and this week's parsha
• After sunset, the Hebrew date moves on to the next day (with a moon icon)
• Light and dark themes that match Windows
• Fully in Hebrew, right to left, when Windows is in Hebrew (or pick the language yourself)
• Israel or diaspora holiday schedule
• Advanced options: astronomical calculator (NOAA, SPA or Meeus), elevation, astronomical chatzos, candle-lighting minutes
• Starts with Windows (optional) so reminders keep working
• No account, no ads, no tracking

Calculations use Kosher.Zmanim, a .NET port of the KosherJava zmanim library. Zmanim are calculated, not a psak; check with your rav.

### Short description
The day's zmanim in your notification area, with reminders before any zman.

### What's new in this version
New: an ⓘ button beside every zman in Settings explains what it is, the opinion behind it and its sources, in plain English or Hebrew. Zemaneh Yosef zmanim: plag hamincha Yalkut Yosef, tzet 13.5 and 20 zmaniyot, tzet Shabbat (a set number of minutes, or by the Amudei Horaah calendar, shown only when Shabbat or Yom Tov ends), and an Amudei Horaah switch for the 72 zmaniyot zmanim. Search finds Sephardi names too. Also: the day's Daf Yomi under the date, off until you turn it on (Settings › Advanced), in Hebrew or with Sephardi names to match the app. Also shows when Kiddush Levana can next be said, or until when it can still be said, with the moon's phase and a note when the moon has already set. Choose when it starts and when it ends, including Rabbi Ovadia Yosef's opinion (the whole night of the 15th). Sephardi names for zmanim, months and holidays (Settings › General). A new About tab in Settings. A calendar button to jump to any date, by the Gregorian or the Hebrew calendar. A shorter default list of zmanim, and reminders are off until you turn them on.

### Product features (one per line in Partner Center)
- Today's zmanim in the notification area, one click away
- Next zman with a live countdown
- Choose from 170+ zmanim, each with a plain-language explanation
- Reminders a set number of minutes before any zman
- Daf Yomi under the date (optional)
- Device location, a chosen city, or exact coordinates
- Hebrew date, holidays, Omer and weekly parsha
- Light and dark themes
- Full Hebrew interface
- No account, no ads, no tracking

### Screenshot captions
1. Today's zmanim, one click away from the notification area.
2. Choose which zmanim to show from more than 170.
3. Get a reminder before any zman.
4. Use your device's location, or any city.
5. Light and dark themes that match Windows.
6. Fully in Hebrew too.

### Search terms (up to 7)
zmanim · zmanim times · Jewish calendar · Hebrew calendar · halachic times · shema time · luach

### Copyright and trademark info
© Elyahu41. Licensed under LGPL-2.1.

---

## Store listing: Hebrew (he-il)

Optional. Add Hebrew under **Store listings › Manage additional languages**. The same screenshots can be used.

### שם המוצר
Zmanim Tray Widget *(שם המוצר צריך להיות שם ששמרתם ב-Partner Center; אפשר לשמור גם שם עברי ולהשתמש בו כאן)*

### תיאור

זמנים מציג את זמני היום באזור ההודעות של Windows. לחיצה על סמל השמש פותחת את זמני היום, את הזמן הבא עם ספירה לאחור, ואת התאריך העברי. לחיצה מחוץ לחלון סוגרת אותו.

בחרו בדיוק אילו זמנים יוצגו מתוך כל הזמנים של לוח הזמנים המקיף: עלות השחר, משיכיר, הנץ החמה, סוף זמן קריאת שמע ותפילה (מג״א וגר״א), חצות, מנחה גדולה ומנחה קטנה, פלג המנחה, שקיעה, צאת הכוכבים ועוד הרבה. הזמנים מוצגים לפי הסדר, ואפשר לעבור בין הימים בעזרת החצים.

אפשר לקבוע תזכורת לכל זמן ולבחור כמה דקות לפני. התראה של Windows תזכיר לכם גם כשהחלון סגור.

האפליקציה יכולה להשתמש במיקום של המכשיר ולהתעדכן כל 30 דקות, או שאפשר לחפש עיר, או להזין קואורדינטות, גובה ואזור זמן מדויקים.

• תאריך עברי, חגים, חנוכה וספירת העומר, ופרשת השבוע
• אחרי השקיעה התאריך העברי עובר ליום הבא (עם סמל ירח)
• ערכת נושא בהירה וכהה בהתאם ל-Windows
• ממשק מלא בעברית, מימין לשמאל, כש-Windows בעברית (או לפי בחירתכם)
• לוח חגים של ארץ ישראל או של חוץ לארץ
• אפשרויות מתקדמות: מחשבון אסטרונומי (NOAA,‏ SPA או Meeus), גובה, חצות אסטרונומי, דקות להדלקת נרות
• הפעלה עם Windows (לבחירתכם) כדי שהתזכורות ימשיכו לעבוד
• בלי חשבון, בלי פרסומות, בלי מעקב

החישובים נעשים בספריית Kosher.Zmanim, גרסת ‎.NET של ספריית הזמנים KosherJava. הזמנים מחושבים ואינם פסק הלכה; התייעצו עם הרב.

### תיאור קצר
זמני היום באזור ההודעות, עם תזכורות לפני כל זמן.

### מה חדש בגרסה זו
חדש: כפתור ⓘ ליד כל זמן בהגדרות מסביר מהו הזמן, על איזו שיטה הוא מבוסס ומה מקורותיו, בשפה פשוטה בעברית או באנגלית. כמו כן: הדף היומי מתחת לתאריך, כבוי עד שמפעילים אותו (הגדרות › מתקדם), בעברית או בנוסח ספרדי בהתאם לאפליקציה. כמו כן מוצג מתי אפשר לומר קידוש לבנה בפעם הבאה, או עד מתי עוד אפשר, עם מופע הירח והערה כשהירח כבר שקע. אפשר לבחור את תחילת הזמן ואת סופו, כולל שיטת הרב עובדיה יוסף (כל ליל ט״ו). שמות זמנים בנוסח ספרדי (הגדרות › כללי). לשונית "אודות" חדשה בהגדרות. כפתור לוח שנה למעבר לכל תאריך, לפי הלוח הלועזי או העברי. רשימת זמנים קצרה יותר כברירת מחדל, והתזכורות כבויות עד שמפעילים אותן.

### תכונות המוצר
- זמני היום באזור ההודעות, בלחיצה אחת
- הזמן הבא עם ספירה לאחור
- בחירה מתוך יותר מ-170 זמנים, לכל אחד הסבר בשפה פשוטה
- תזכורות כמה דקות לפני כל זמן
- הדף היומי מתחת לתאריך (לבחירה)
- מיקום המכשיר, עיר לבחירה או קואורדינטות מדויקות
- תאריך עברי, חגים, ספירת העומר ופרשת השבוע
- ערכת נושא בהירה וכהה
- ממשק מלא בעברית
- בלי חשבון, בלי פרסומות, בלי מעקב

### כיתובים לצילומי המסך
1. זמני היום, בלחיצה אחת מאזור ההודעות.
2. בחרו אילו זמנים להציג מתוך יותר מ-170.
3. תזכורת לפני כל זמן.
4. מיקום המכשיר, או כל עיר.
5. ערכת נושא בהירה וכהה בהתאם ל-Windows.
6. גם בעברית מלאה.

### מילות חיפוש
זמנים · זמני היום · לוח שנה עברי · זמני תפילה · סוף זמן קריאת שמע · לוח · zmanim
