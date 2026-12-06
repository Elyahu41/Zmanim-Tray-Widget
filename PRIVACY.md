# Privacy policy

**Zmanim Tray Widget** (also shown as "Zmanim") · Last updated: December 6, 2026

Zmanim Tray Widget has no accounts, ads, analytics or telemetry. It calculates zmanim on your computer, does not collect or sell personal data, and its developer receives no data from it. It only goes online in the cases below.

## What leaves your computer

| When | Sent to | What is sent |
|---|---|---|
| You use **this device's location**, and the app finds you have moved more than about 2 km (or it has no place name yet) | [OpenStreetMap Nominatim](https://osmfoundation.org/wiki/Privacy_Policy) (`nominatim.openstreetmap.org`) | Your latitude and longitude, to look up the place name |
| Same as above | [Open-Meteo](https://open-meteo.com/en/terms#privacy) (`api.open-meteo.com`) | Your latitude and longitude, to look up the elevation |
| You **search for a city** in Settings | [Open-Meteo](https://open-meteo.com/en/terms#privacy) (`geocoding-api.open-meteo.com`) | The text you typed into the search box |

Each request also includes the app's language (English or Hebrew), so place names come back in that language. Like any web request, these also show the service your IP address. Each service's own privacy policy (linked above) covers how it handles that.

If you **choose a location** or **enter coordinates**, the app never contacts these services, except when you search for a city yourself.

## Device location

In device-location mode, the app asks Windows for your position when it starts, every 30 minutes, after the PC wakes from sleep, and when you click Refresh. Windows location services provides the position. You can turn this off in Windows Settings › Privacy & security › Location, or switch the app to a chosen location.

## What is stored on your computer

- Your settings, including your chosen and last device locations, are saved in `%APPDATA%\ZmanimTray\settings.json`. Nothing is uploaded.
- **Start with Windows:** the Microsoft Store version uses a Windows startup task, which you can also turn off in Windows Settings › Apps › Startup. The standalone exe instead adds an entry named `ZmanimTray` under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run`. Turning the setting off removes it.

To remove everything, uninstall the app (or turn off **Start with Windows** and delete the exe), then delete the `%APPDATA%\ZmanimTray` folder.

## Changes and contact

If this policy changes, the new version will be posted here with a new date. Questions: open an issue at [github.com/Elyahu41/Zmanim-Tray-Widget/issues](https://github.com/Elyahu41/Zmanim-Tray-Widget/issues).
