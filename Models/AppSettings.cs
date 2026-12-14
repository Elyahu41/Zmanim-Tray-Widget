using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ZmanimTray.Models;

public enum LocationMode { Device, Chosen, Manual }
public enum ThemeChoice { System, Light, Dark }
public enum AppLanguage { System, English, Hebrew }
public enum ZmanNameStyle { Ashkenazi, Sephardi }
/// <summary>When Kiddush Levana may first be said.</summary>
public enum KiddushLevanaStart { ThreeDays, SevenDays }
/// <summary>
/// When Kiddush Levana may last be said. WholeNightOf15th: Rabbi Ovadia Yosef's opinion that the exact
/// time doesn't matter and it may be said all of the night of the 15th, until dawn.
/// </summary>
public enum KiddushLevanaEnd { HalfwayBetweenMoldos, FifteenDays, WholeNightOf15th }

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
        "GetSofZmanShmaMGA72Minutes",
        "GetSofZmanShmaGRA",
        "GetSofZmanTfilaGRA",
        "GetMinchaGedolaGRAGreaterThan30",
        "GetSeaLevelSunset",
        "GetTzaisGeonim8Point5Degrees",
        "GetTzais72Minutes",
    ];

    /// <summary>No reminders until the user turns one on.</summary>
    public static Dictionary<string, int> DefaultReminders() => [];

    // Defaults of version 1, so settings that were never changed can move to the new defaults.
    static readonly string[] V1DefaultZmanim =
    [
        "GetAlos16Point1Degrees", "GetMisheyakir10Point2Degrees", "GetSeaLevelSunrise",
        "GetSofZmanShmaMGA16Point1Degrees", "GetSofZmanShmaMGA72Minutes", "GetSofZmanShmaGRA",
        "GetSofZmanTfilaMGA72Minutes", "GetSofZmanTfilaGRA", "GetSunTransit", "GetMinchaGedolaGRA",
        "GetPlagHaminchaGRA", "GetSeaLevelSunset", "GetTzaisGeonim8Point5Degrees", "GetTzais72Minutes",
    ];
    static readonly string[] V1DefaultReminders =
        ["GetSofZmanShmaMGA72Minutes", "GetSofZmanShmaGRA", "GetSofZmanTfilaGRA", "GetSeaLevelSunset"];

    const int CurrentVersion = 3;
    public int SettingsVersion { get; set; }

    /// <summary>Moves settings saved by an older version to this one. Choices the user changed are kept.</summary>
    public void Upgrade()
    {
        if (SettingsVersion < 2)
        {
            if (VisibleZmanim.SequenceEqual(V1DefaultZmanim)) VisibleZmanim = [.. DefaultZmanim];
            if (Reminders.Count == V1DefaultReminders.Length && V1DefaultReminders.All(Reminders.ContainsKey)
                && Reminders.Values.All(m => m == 15))
                Reminders = DefaultReminders();
        }
        if (SettingsVersion < 3)
        {
            switch (KiddushLevana)
            {
                case "SevenDaysToFifteen":
                    KiddushLevanaStart = KiddushLevanaStart.SevenDays;
                    KiddushLevanaEnd = KiddushLevanaEnd.FifteenDays;
                    break;
                case "Hidden":
                    ShowKiddushLevana = false;
                    break;
            }
            KiddushLevana = null;
        }
        SettingsVersion = CurrentVersion;
    }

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
    public ZmanNameStyle NameStyle { get; set; } = ZmanNameStyle.Ashkenazi;
    public bool Use24Hour { get; set; }
    public bool ShowSeconds { get; set; }
    public bool StartWithWindows { get; set; } = true;
    public bool InIsrael { get; set; }
    public bool HasShownWelcome { get; set; }

    // Advanced
    public string Calculator { get; set; } = "NOAA";
    public bool UseElevation { get; set; }
    public bool UseAstronomicalChatzos { get; set; } // off: chatzos is half the day, astronomical only when that can't be calculated
    public double CandleLightingOffset { get; set; } = 18;
    /// <summary>Zemaneh Yosef zmanim by the Amudei Horaah calendar (adjusted for the distance from the equator).</summary>
    public bool AmudeiHoraah { get; set; }
    /// <summary>"Tzais Shabbos": minutes after sunset that Shabbos and Yom Tov end.</summary>
    public double ShabbosEndMinutes { get; set; } = 40;
    public bool ShowKiddushLevana { get; set; } = true;
    public KiddushLevanaStart KiddushLevanaStart { get; set; } = KiddushLevanaStart.ThreeDays;
    public KiddushLevanaEnd KiddushLevanaEnd { get; set; } = KiddushLevanaEnd.HalfwayBetweenMoldos;
    public bool ShowDafYomi { get; set; }
    /// <summary>The single Kiddush Levana setting of version 1.0.1; read once by <see cref="Upgrade"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? KiddushLevana { get; set; }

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
        AppSettings? s = null;
        try
        {
            if (File.Exists(FilePath))
                s = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath), Options);
        }
        catch { /* corrupt file: fall back to defaults */ }
        s ??= new AppSettings();
        s.Upgrade();
        return s;
    }

    public static void Save(AppSettings settings)
    {
        Directory.CreateDirectory(Folder);
        var tmp = FilePath + ".tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(settings, Options));
        File.Move(tmp, FilePath, overwrite: true);
    }
}
