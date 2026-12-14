using System.Windows;
using System.Windows.Threading;
using Microsoft.Win32;
using ZmanimTray.Models;
using ZmanimTray.Services;
using ZmanimTray.Views;
using Forms = System.Windows.Forms;

namespace ZmanimTray;

public partial class App : Application
{
    public static new App Current => (App)Application.Current;

    const string MutexName = "ZmanimTray.SingleInstance";
    const string ShowEventName = "ZmanimTray.ShowPopup";
    static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(30);

    Mutex? _mutex;
    EventWaitHandle? _showEvent;
    Forms.NotifyIcon? _tray;
    PopupWindow? _popup;
    SettingsWindow? _settingsWindow;
    readonly DispatcherTimer _refreshTimer = new() { Interval = RefreshInterval };
    readonly DispatcherTimer _tickTimer = new() { Interval = TimeSpan.FromSeconds(20) };
    readonly ReminderService _reminders = new();
    DateOnly _lastDay;
    bool _refreshing;

    public AppSettings Settings { get; private set; } = new();

    /// <summary>The location the zmanim are calculated for right now.</summary>
    public LocationInfo? Location { get; private set; }

    /// <summary>Short status for the popup footer (last update or a location problem).</summary>
    public string Status { get; private set; } = "";
    public bool StatusIsError { get; private set; }

    /// <summary>Raised on the UI thread whenever zmanim should be redrawn.</summary>
    public event Action? DataChanged;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        // Snapshot mode for automated screenshots: --snapshot <folder>
        var snapIdx = Array.IndexOf(e.Args, "--snapshot");
        if (snapIdx >= 0 && snapIdx + 1 < e.Args.Length)
        {
            var locIdx = Array.IndexOf(e.Args, "--location");
            Snapshot.Run(this, e.Args[snapIdx + 1], e.Args.Contains("--dark"), e.Args.Contains("--he"), e.Args.Contains("--sephardi"),
                locIdx >= 0 && locIdx + 1 < e.Args.Length ? e.Args[locIdx + 1] : null);
            return;
        }

        _mutex = new Mutex(true, MutexName, out bool isFirst);
        if (!isFirst)
        {
            // Already running: ask the running copy to show itself.
            try { EventWaitHandle.OpenExisting(ShowEventName).Set(); } catch { }
            Shutdown();
            return;
        }
        _showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        new Thread(() =>
        {
            while (_showEvent.WaitOne())
                Dispatcher.BeginInvoke(() => ShowPopup());
        }) { IsBackground = true }.Start();

        Settings = SettingsStore.Load();
        Loc.Init(Settings.Language);
        ZmanDef.Sephardi = Settings.NameStyle == ZmanNameStyle.Sephardi;
        ZmanDef.ShabbosEndMinutes = Settings.ShabbosEndMinutes;
        ApplyTheme();
        StartupManager.Apply(Settings.StartWithWindows);
        Location = CurrentConfiguredLocation();

        CreateTray();

        _refreshTimer.Tick += async (_, _) => await RefreshAsync();
        _refreshTimer.Start();
        _tickTimer.Tick += (_, _) => Tick();
        _tickTimer.Start();
        _reminders.ReminderDue += (title, body) => ShowNotification(title, body);

        SystemEvents.PowerModeChanged += async (_, a) =>
        {
            if (a.Mode == PowerModes.Resume) await Dispatcher.InvokeAsync(RefreshAsync).Task.Unwrap();
        };
        SystemEvents.UserPreferenceChanged += (_, a) =>
        {
            if (a.Category == UserPreferenceCategory.General && Settings.Theme == ThemeChoice.System)
                Dispatcher.BeginInvoke(ApplyTheme);
        };
        SystemEvents.TimeChanged += (_, _) => Dispatcher.BeginInvoke(() => DataChanged?.Invoke());

        _lastDay = Location is null ? DateOnly.FromDateTime(DateTime.Now) : ZmanimService.Today(Location);
        _ = RefreshAsync();

        if (!Settings.HasShownWelcome)
        {
            Settings.HasShownWelcome = true;
            SettingsStore.Save(Settings);
            ShowNotification(Loc.T("Zmanim is running"),
                Loc.T("Click the sun icon in the notification area to see today's zmanim. Right-click it for settings."));
        }

        // Started at sign-in (Run key for the exe, startup task for the MSIX): stay in the tray.
        if (!e.Args.Contains("--background") && !PackageInfo.LaunchedByStartupTask())
            ShowPopup();
    }

    LocationInfo? CurrentConfiguredLocation() => Settings.LocationMode switch
    {
        LocationMode.Chosen => Settings.ChosenLocation,
        LocationMode.Manual => Settings.ManualLocation,
        _ => Settings.LastDeviceLocation,
    };

    /// <summary>Re-reads the device location (if used) and recalculates.</summary>
    public async Task RefreshAsync()
    {
        if (_refreshing) return;
        _refreshing = true;
        try
        {
            if (Settings.LocationMode == LocationMode.Device)
            {
                try
                {
                    var loc = await LocationService.GetDeviceLocationAsync(Settings.LastDeviceLocation);
                    Settings.LastDeviceLocation = loc;
                    SettingsStore.Save(Settings);
                    Location = loc;
                    SetStatus(UpdatedNow(), false);
                }
                catch (Exception ex)
                {
                    Location = Settings.LastDeviceLocation;
                    var msg = ex is InvalidOperationException ? ex.Message : Loc.T("Couldn't get your location right now.");
                    SetStatus(Location is null ? msg : Loc.F("{0} Using the last known location.", msg), true);
                }
            }
            else
            {
                Location = CurrentConfiguredLocation();
                SetStatus(Location is null ? Loc.T("Choose a location in Settings.") : UpdatedNow(), Location is null);
            }
        }
        finally
        {
            _refreshing = false;
            DataChanged?.Invoke();
            UpdateTrayText();
        }
    }

    string UpdatedNow()
    {
        var shortTime = new AppSettings { Use24Hour = Settings.Use24Hour };
        return Loc.F("Updated {0}", ZmanimService.FormatTime(DateTimeOffset.Now, shortTime));
    }

    void SetStatus(string text, bool error)
    {
        Status = text;
        StatusIsError = error;
    }

    void Tick()
    {
        _reminders.Check(Location, Settings);
        UpdateTrayText();
        var today = Location is null ? DateOnly.FromDateTime(DateTime.Now) : ZmanimService.Today(Location);
        if (today != _lastDay)
        {
            _lastDay = today;
            _popup?.GoToToday();
        }
        DataChanged?.Invoke();
    }

    // ---------- Settings ----------

    public void SaveSettings(AppSettings updated)
    {
        bool languageChanged = updated.Language != Settings.Language;
        Settings = updated;
        SettingsStore.Save(Settings);
        if (languageChanged)
        {
            Loc.Init(Settings.Language);
            ZmanDef.Sephardi = Settings.NameStyle == ZmanNameStyle.Sephardi;
            ZmanDef.ShabbosEndMinutes = Settings.ShabbosEndMinutes;
            // Windows translate their text when created, so start the popup afresh.
            _popup?.Close();
            _popup = null;
            if (_tray is not null) _tray.ContextMenuStrip = BuildTrayMenu();
            Status = "";
        }
        ZmanDef.Sephardi = Settings.NameStyle == ZmanNameStyle.Sephardi;
        ZmanDef.ShabbosEndMinutes = Settings.ShabbosEndMinutes;
        ApplyTheme();
        StartupManager.Apply(Settings.StartWithWindows);
        Location = CurrentConfiguredLocation(); // show the new location at once
        DataChanged?.Invoke();
        UpdateTrayText();
        _ = RefreshAsync();
    }

    public void ApplyTheme()
    {
        bool light = Settings.Theme switch
        {
            ThemeChoice.Light => true,
            ThemeChoice.Dark => false,
            _ => ThemeDetector.SystemUsesLightTheme(),
        };
        var dicts = Resources.MergedDictionaries;
        dicts[0] = new ResourceDictionary
        {
            Source = new Uri(light ? "pack://application:,,,/Themes/Light.xaml" : "pack://application:,,,/Themes/Dark.xaml", UriKind.Absolute),
        };
        IsDarkTheme = !light;
    }

    public bool IsDarkTheme { get; private set; }

    // ---------- Tray ----------

    Forms.ContextMenuStrip BuildTrayMenu()
    {
        var menu = new Forms.ContextMenuStrip { RightToLeft = Loc.IsHebrew ? Forms.RightToLeft.Yes : Forms.RightToLeft.No };
        menu.Items.Add(Loc.T("Show zmanim"), null, (_, _) => ShowPopup());
        menu.Items.Add(Loc.T("Settings…"), null, (_, _) => ShowSettings());
        menu.Items.Add(Loc.T("Refresh location"), null, async (_, _) => await RefreshAsync());
        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add(Loc.T("Exit"), null, (_, _) => ExitApp());
        return menu;
    }

    void CreateTray()
    {
        _tray = new Forms.NotifyIcon
        {
            Icon = IconFactory.CreateIcon(32),
            Text = Loc.T("Zmanim"),
            Visible = true,
            ContextMenuStrip = BuildTrayMenu(),
        };
        _tray.MouseClick += (_, a) =>
        {
            if (a.Button == Forms.MouseButtons.Left) TogglePopup();
        };
        _tray.BalloonTipClicked += (_, _) => ShowPopup();
    }

    void UpdateTrayText()
    {
        if (_tray is null) return;
        var text = Loc.T("Zmanim");
        if (Location is not null)
        {
            var next = NextZman();
            if (next is not null)
                text = Loc.F("Next: {0} {1}", next.Def.Name, ZmanimService.FormatTime(next.Time, Settings));
            else
                text = Loc.F("Zmanim · {0}", Location.DisplayName);
        }
        _tray.Text = text.Length > 127 ? text[..127] : text;
    }

    /// <summary>The next upcoming zman among those shown (today, else tomorrow).</summary>
    public ZmanResult? NextZman()
    {
        if (Location is null) return null;
        var now = DateTimeOffset.Now;
        var today = ZmanimService.Today(Location);
        foreach (var d in new[] { today, today.AddDays(1) })
        {
            var next = ZmanimService.ComputeVisible(d, Location, Settings)
                .FirstOrDefault(r => r.Time is { } t && t > now);
            if (next is not null) return next;
        }
        return null;
    }

    public void ShowNotification(string title, string body)
    {
        _tray?.ShowBalloonTip(10000, title, body, Forms.ToolTipIcon.None);
    }

    // ---------- Windows ----------

    DateTime _popupHiddenAt;

    void TogglePopup()
    {
        // Clicking the tray icon while the popup is open deactivates (hides) it first;
        // don't immediately reopen it.
        if ((DateTime.Now - _popupHiddenAt).TotalMilliseconds < 400) return;
        if (_popup is { IsVisible: true }) _popup.Hide();
        else ShowPopup();
    }

    public void ShowPopup()
    {
        if (_popup is null)
        {
            _popup = new PopupWindow();
            _popup.Hidden += () => _popupHiddenAt = DateTime.Now;
        }
        _popup.ShowNearTray();
    }

    public void ShowSettings(string? tab = null)
    {
        _popup?.Hide();
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow();
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        if (tab is not null) _settingsWindow.SelectTab(tab);
        _settingsWindow.Show();
        if (_settingsWindow.WindowState == WindowState.Minimized) _settingsWindow.WindowState = WindowState.Normal;
        _settingsWindow.Activate();
    }

    public void ExitApp()
    {
        if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); }
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (_tray is not null) { _tray.Visible = false; _tray.Dispose(); }
        _mutex?.Dispose();
        base.OnExit(e);
    }

    // Used by the snapshot tool.
    internal void SetStateForSnapshot(AppSettings s, LocationInfo loc)
    {
        Settings = s;
        Location = loc;
        Loc.Init(s.Language);
        ZmanDef.Sephardi = s.NameStyle == ZmanNameStyle.Sephardi;
        ZmanDef.ShabbosEndMinutes = s.ShabbosEndMinutes;
        SetStatus(Loc.F("Updated {0}", Loc.IsHebrew ? "9:41" : "9:41 AM"), false);
    }
}
