using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZmanimTray.Models;

public enum LocationMode { Device, Chosen, Manual }
public enum ThemeChoice { System, Light, Dark }
public enum AppLanguage { System, English, Hebrew }

public sealed class LocationInfo
{
    public string Name { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    /// <summary>Meters above sea level.</summary>
    public double Elevation { get; set; }
    /// <summary>IANA or Windows time zone id. Empty means the computer's time zone.</summary>
    public string TimeZoneId { get; set; } = "";

    public TimeZoneInfo GetTimeZone()
    {
        if (string.IsNullOrWhiteSpace(TimeZoneId)) return TimeZoneInfo.Local;
        try { return TimeZoneInfo.FindSystemTimeZoneById(TimeZoneId); }
        catch
        {
            if (TimeZoneInfo.TryConvertIanaIdToWindowsId(TimeZoneId, out var win))
            {
                try { return TimeZoneInfo.FindSystemTimeZoneById(win); } catch { }
            }
            return TimeZoneInfo.Local;
        }
    }

    public string DisplayName => string.IsNullOrWhiteSpace(Name)
        ? $"{Latitude:0.####}, {Longitude:0.####}"
        : Name;

    public LocationInfo Clone() => (LocationInfo)MemberwiseClone();
}

public sealed class AppSettings
{
    public static readonly string[] DefaultZmanim =
    [
        "GetAlos16Point1Degrees",
        "GetMisheyakir10Point2Degrees",
        "GetSeaLevelSunrise",
        "GetSofZmanShmaMGA16Point1Degrees",
        "GetSofZmanShmaMGA72Minutes",
        "GetSofZmanShmaGRA",
        "GetSofZmanTfilaMGA72Minutes",
        "GetSofZmanTfilaGRA",
        "GetSunTransit",
        "GetMinchaGedolaGRA",
        "GetPlagHaminchaGRA",
        "GetSeaLevelSunset",
        "GetTzaisGeonim8Point5Degrees",
        "GetTzais72Minutes",
    ];

    public static Dictionary<string, int> DefaultReminders() => new()
    {
        ["GetSofZmanShmaMGA72Minutes"] = 15,
        ["GetSofZmanShmaGRA"] = 15,
        ["GetSofZmanTfilaGRA"] = 15,
        ["GetSeaLevelSunset"] = 15,
    };

    // Location
    public LocationMode LocationMode { get; set; } = LocationMode.Device;
    public LocationInfo? ChosenLocation { get; set; }
    public LocationInfo? ManualLocation { get; set; }
    public LocationInfo? LastDeviceLocation { get; set; }

    // Zmanim
    public List<string> VisibleZmanim { get; set; } = [.. DefaultZmanim];

    // Reminders: zman id -> minutes before
    public bool RemindersEnabled { get; set; } = true;
    public int DefaultReminderMinutes { get; set; } = 15;
    public Dictionary<string, int> Reminders { get; set; } = DefaultReminders();

    // General
    public ThemeChoice Theme { get; set; } = ThemeChoice.System;
    public AppLanguage Language { get; set; } = AppLanguage.System;
    public bool Use24Hour { get; set; }
    public bool ShowSeconds { get; set; }
    public bool StartWithWindows { get; set; } = true;
    public bool InIsrael { get; set; }
    public bool HasShownWelcome { get; set; }

    // Advanced
    public string Calculator { get; set; } = "NOAA";
    public bool UseElevation { get; set; }
    public bool UseAstronomicalChatzos { get; set; } = true;
    public double CandleLightingOffset { get; set; } = 18;

    public AppSettings Clone()
    {
        var json = JsonSerializer.Serialize(this, SettingsStore.Options);
        return JsonSerializer.Deserialize<AppSettings>(json, SettingsStore.Options)!;
    }
}

public static class SettingsStore
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() },
    };

    public static string Folder { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ZmanimTray");

    static string FilePath => Path.Combine(Folder, "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options) ?? new AppSettings();
        }
        catch { /* corrupt file: fall back to defaults */ }
        return new AppSettings();
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
