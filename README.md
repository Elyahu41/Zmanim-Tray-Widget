# Zmanim Tray Widget

![The Zmanim popup](Store/screenshots/1-popup.png)

A small Windows app that lives in the notification area (system tray). Click the sun icon to see today's zmanim. It can also remind you before the zmanim you pick. Calculations come from [Kosher.Zmanim](https://github.com/Elyahu41/Kosher.Zmanim.NET).

Zmanim are calculated, not a psak. Ask your rav which zmanim to follow.

## Download

<a href="https://apps.microsoft.com/detail/9pjz9vhm55l7"><img src="https://get.microsoft.com/images/en-us%20dark.svg" alt="Get it from Microsoft" width="200"/></a>

Windows 10 (1809) or later, 64-bit. Two forms:

- **[Microsoft Store](https://apps.microsoft.com/detail/9pjz9vhm55l7)** (recommended): installs and updates like any Store app, and works with Smart App Control on.
- **`Zmanim-<version>.exe`** from the [Releases](https://github.com/Elyahu41/Zmanim-Tray-Widget/releases) page: a single file. No installer and no .NET install needed; put it anywhere and run it. It is not code-signed, so the first time Windows SmartScreen may say "Windows protected your PC": click **More info**, then **Run anyway**. PCs with Smart App Control turned on block it.

## Features

- **Tray popup:** Gregorian and Hebrew dates, the parsha or holiday, and the location. A "Next" card shows a countdown, and past zmanim are dimmed. Use ‹ › (or the arrow keys) to move between days, or the calendar button to jump to any date by the Gregorian or the Hebrew calendar. Esc closes it.
- **Choose your zmanim:** pick from every zman `ComprehensiveZmanimCalendar` offers (170+), including sunrise and sunset. Zmanim that the library marks for stringent use only carry a "Lechumra only" note. The ⓘ beside each name explains the zman in plain English or Hebrew: what it is, the opinion behind it, and its sources (rewritten from the KosherJava documentation; `check-zman-info.ps1` lists the ones to revisit when the library's docs change). The default list:
  Alos 16.1°, Misheyakir 10.2°, Sunrise (Sea Level), Sof Zman Shma MG"A 72 Minutes, Sof Zman Shma GR"A, Sof Zman Tfila GR"A, Mincha Gedola GR"A (At Least 30 Min), Sunset (Sea Level), Tzais Geonim 8.5°, Tzais 72 Minutes.
- **Sephardi names:** Settings › General › Zman names switches to Sephardi forms (Sof Zeman Shema, Sheqi'a, Tzet), in English and in Hebrew.
- **Kiddush Levana:** under the date, when it can next be said, or until when it can still be said, with the moon's phase. The start (3 or 7 days after the molad) and the end (halfway to the next molad, 15 days, or the whole night of the 15th per Rabbi Ovadia Yosef) are set separately.
- **Daf Yomi:** optionally, the day's daf under the date (Settings › Advanced), in Hebrew or with Sephardi spelling to match the app.
- **Location:** use the device's location (Windows location services), search for a city, or enter latitude, longitude, elevation and time zone yourself.
- **Background refresh:** every 30 minutes, after the PC wakes from sleep, and at midnight. With the device's location it gets a fresh fix. With a chosen location it only recalculates.
- **Reminders:** off until you turn them on. A bell on each zman, with its own "minutes before". A Windows notification shows at that time. Reminders missed while the PC slept are skipped, not shown late.
- **Hebrew:** when Windows is in Hebrew (or when you choose it under Settings › General › Language), the whole app is in Hebrew and right to left, including every zman name.
- **After sunset** the Hebrew date moves on to the next day, with a moon beside it.
- **Settings:** light, dark or match-Windows theme; 12/24-hour time; seconds; In Israel; start with Windows. Advanced settings cover the calculator (NOAA, SPA, Meeus), elevation, astronomical chatzos and candle-lighting minutes.
- **Zemaneh Yosef zmanim:** the zmanim of the Zemaneh Yosef (Rabbi Ovadiah Yosef Calendar) app: misheyakir 66 and 60 zmaniyot, plag hamincha Yalkut Yosef, tzet 13.5 and 20 zmaniyot, Rabbeinu Tam and tzet Shabbat by the Amudei Horaah calendar, and tzet Shabbat a set number of minutes after sunset (40 by default). Tzet Shabbat shows only on the day Shabbat or Yom Tov ends, and earlier tzet times are dimmed then. An Amudei Horaah switch (Settings › Advanced) calculates the 72 zmaniyot zmanim as that calendar does.

## Build from source

Needs the .NET 10 SDK.

```powershell
dotnet run
```

Release builds (needs the Windows SDK for `makeappx.exe`; it comes with Visual Studio's Windows workloads):

```powershell
.\build.ps1
```

This writes two files to `dist\`:

- `Zmanim-<version>.exe`: the single self-contained exe to send to people.
- `Zmanim_<version>_x64.msix`: the package for the Microsoft Store. It is unsigned on purpose; the Store signs it.

The version comes from `<Version>` in `ZmanimTray.csproj`. Pushing a tag like `v1.0.0` runs the same build on GitHub Actions and attaches both files to a GitHub release.

To build against a local Kosher.Zmanim.NET checkout instead of the NuGet package, add `-p:LocalZmanim=<path>\src\Kosher.Zmanim\Kosher.Zmanim.csproj` to a `dotnet build`.

`Zmanim.exe --snapshot <folder> [--dark] [--he]` renders the popup and every settings tab to PNG files, for checking the design. `Store\make-screenshots.ps1` turns them into the Microsoft Store screenshots.

Unsigned builds are blocked on PCs where Smart App Control is on.

## Publishing to the Microsoft Store

The app is published as [Zmanim Tray Widget](https://apps.microsoft.com/detail/9pjz9vhm55l7) and managed in [Partner Center](https://partner.microsoft.com/dashboard). `build.ps1` already has its Product identity values, so `dist\Zmanim_<version>_x64.msix` is ready to upload.

- [Store/listing.md](Store/listing.md): the text for every listing field (English and Hebrew), the age-rating answers and the `runFullTrust` justification.
- [Store/screenshots](Store/screenshots): the Store screenshots.
- Privacy policy URL: https://github.com/Elyahu41/Zmanim-Tray-Widget/blob/main/PRIVACY.md

For each update, raise `<Version>` in `ZmanimTray.csproj`, rebuild and upload the new MSIX.

To regenerate the icons (app icon and Store logos), run `Packaging\make-icons.ps1`.

## Privacy

This program sends your location to OpenStreetMap and Open-Meteo to look up the place name and elevation, but only when you use the device's location. It sends your search text to Open-Meteo when you search for a city. Nothing else leaves your computer, and there are no accounts, ads or analytics. See the [privacy policy](PRIVACY.md) for details.

## License

[GNU Lesser General Public License v2.1](LICENSE) (LGPL-2.1-only), the same license as Kosher.Zmanim.
