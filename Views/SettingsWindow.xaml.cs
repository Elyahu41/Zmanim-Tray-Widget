using System.ComponentModel;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using ZmanimTray.Models;
using ZmanimTray.Services;

namespace ZmanimTray.Views;

public sealed class ZmanSettingRow : INotifyPropertyChanged
{
    public required ZmanDef Def { get; init; }
    public string Name => Def.Name;
    public required string TodayTime { get; init; }
    public DateTimeOffset? SortTime { get; init; }
    public string? Caution => Def.Caution is null ? null : Loc.T("Lechumra only");
    public string? CautionFull => Def.Caution;
    public string MinLabel => Loc.T("min");
    public string MinutesTip => Loc.T("Minutes before");
    public Visibility CautionVisibility => Def.Caution is null ? Visibility.Collapsed : Visibility.Visible;
    public string? Info => ZmanInfo.For(Def.Id);
    /// <summary>The first paragraph, for the hover tooltip; a click shows all of it.</summary>
    public string? InfoSummary => Info?.Split("\n\n")[0];
    public string InfoLabel => Loc.F("About {0}", Name);
    public Visibility InfoVisibility => Info is null ? Visibility.Collapsed : Visibility.Visible;

    bool _show, _remind;
    string _minutes = "15";

    public bool Show { get => _show; set => Set(ref _show, value); }
    public bool Remind { get => _remind; set => Set(ref _remind, value); }
    public string Minutes { get => _minutes; set => Set(ref _minutes, value); }

    public int MinutesValue => int.TryParse(Minutes, out var m) ? Math.Clamp(m, 0, 24 * 60) : 0;

    public event PropertyChangedEventHandler? PropertyChanged;
    void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public partial class SettingsWindow : Window
{
    readonly AppSettings _s;
    List<ZmanSettingRow> _rows = [];
    ICollectionView? _view;
    LocationInfo? _deviceLoc;
    LocationInfo? _chosenLoc;
    bool _loading = true;

    public SettingsWindow()
    {
        InitializeComponent();
        Icon = IconFactory.CreateImageSource(32);
        Loc.Apply(this);
        LangHebrew.FlowDirection = FlowDirection.RightToLeft;
        LangEnglish.FlowDirection = FlowDirection.LeftToRight;
        ManualTz.FlowDirection = FlowDirection.LeftToRight; // Windows time zone names, e.g. "(UTC-05:00) Eastern Time"
        _s = App.Current.Settings.Clone();
        _deviceLoc = _s.LastDeviceLocation?.Clone();
        _chosenLoc = _s.ChosenLocation?.Clone();
        LoadAll();
        _loading = false;
    }

    public void SelectTab(string tag)
    {
        foreach (TabItem t in Tabs.Items)
            if ((string)t.Tag == tag) { Tabs.SelectedItem = t; break; }
    }

    // ================= Load =================

    /// <summary>A few names in the chosen style, e.g. "Sof Zeman Shema GR"A · Sheqi'a (Mishor) · Tzet Geonim 8.5°".</summary>
    /// <summary>Shows a zman's full explanation under its ⓘ button until the next click elsewhere.</summary>
    void Info_Click(object sender, RoutedEventArgs e)
    {
        var button = (Button)sender;
        if (button.DataContext is not ZmanSettingRow { Info: not null } row) return;
        var card = InfoCard(row);
        var popup = new System.Windows.Controls.Primitives.Popup
        {
            PlacementTarget = button,
            Placement = System.Windows.Controls.Primitives.PlacementMode.Bottom,
            StaysOpen = false,
            AllowsTransparency = true,
            Child = card,
        };
        card.KeyDown += (_, k) => { if (k.Key == Key.Escape) popup.IsOpen = false; };
        popup.Opened += (_, _) => card.Focus();
        popup.IsOpen = true;
    }

    /// <summary>The card with a zman's name and full explanation (also used by Snapshot).</summary>
    internal Border InfoCard(ZmanSettingRow row)
    {
        var text = new TextBlock { Text = row.Info, TextWrapping = TextWrapping.Wrap, MaxWidth = 400, FontSize = 13 };
        text.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        var title = new TextBlock { Text = row.Name, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8), MaxWidth = 400, TextWrapping = TextWrapping.Wrap };
        title.SetResourceReference(TextBlock.ForegroundProperty, "TextPrimary");
        // A popup inherits from its target, the ⓘ button, whose font is the icon font.
        text.FontFamily = title.FontFamily = (FontFamily)FindResource("UiFont");
        title.FontSize = 13;
        var card = new Border
        {
            Style = (Style)FindResource("Card"),
            Margin = new Thickness(0, 4, 0, 0),
            FlowDirection = FlowDirection,
            Child = new ScrollViewer
            {
                MaxHeight = 360,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Content = new StackPanel { Children = { title, text } },
            },
            Focusable = true,
        };
        return card;
    }

    void UpdateNamesExample()
    {
        bool sephardi = NamesSephardi.IsChecked == true;
        var ids = new[] { "GetSofZmanShmaGRA", "GetSeaLevelSunset", "GetTzaisGeonim8Point5Degrees" };
        NamesExample.Text = string.Join(" · ", ids.Where(ZmanCatalog.ById.ContainsKey).Select(id => ZmanCatalog.ById[id]).Select(z =>
            (Loc.IsHebrew, sephardi) switch
            {
                (true, true) => z.SephardiHebrewName,
                (true, false) => z.HebrewName,
                (false, true) => z.SephardiEnglishName,
                _ => z.EnglishName,
            }));
    }

    void LoadAll()
    {
        LoadZmanim();

        // Location
        ModeDevice.IsChecked = _s.LocationMode == LocationMode.Device;
        ModeChosen.IsChecked = _s.LocationMode == LocationMode.Chosen;
        ModeManual.IsChecked = _s.LocationMode == LocationMode.Manual;
        UpdateDeviceStatus(App.Current.Settings.LocationMode == LocationMode.Device && App.Current.StatusIsError
            ? App.Current.Status : null);
        UpdateChosenText();

        var zones = TimeZoneInfo.GetSystemTimeZones().ToList();
        ManualTz.ItemsSource = zones;
        var m = _s.ManualLocation;
        if (m is not null)
        {
            ManualName.Text = m.Name;
            ManualLat.Text = m.Latitude.ToString(CultureInfo.InvariantCulture);
            ManualLon.Text = m.Longitude.ToString(CultureInfo.InvariantCulture);
            ManualElev.Text = m.Elevation.ToString(CultureInfo.InvariantCulture);
            SelectZone(m.GetTimeZone());
        }
        else
        {
            ManualElev.Text = "0";
            SelectZone(TimeZoneInfo.Local);
        }
        UpdateModePanels();

        // Reminders
        RemindersEnabled.IsChecked = _s.RemindersEnabled;
        DefaultMinutes.Text = _s.DefaultReminderMinutes.ToString(CultureInfo.InvariantCulture);
        UpdateReminderSummary();

        // General
        ThemeSystem.IsChecked = _s.Theme == ThemeChoice.System;
        ThemeLight.IsChecked = _s.Theme == ThemeChoice.Light;
        ThemeDark.IsChecked = _s.Theme == ThemeChoice.Dark;
        LangSystem.IsChecked = _s.Language == AppLanguage.System;
        LangEnglish.IsChecked = _s.Language == AppLanguage.English;
        LangHebrew.IsChecked = _s.Language == AppLanguage.Hebrew;
        NamesAshkenazi.Checked += (_, _) => UpdateNamesExample();
        NamesSephardi.Checked += (_, _) => UpdateNamesExample();
        NamesSephardi.IsChecked = _s.NameStyle == ZmanNameStyle.Sephardi;
        NamesAshkenazi.IsChecked = _s.NameStyle == ZmanNameStyle.Ashkenazi;
        Use24Hour.IsChecked = _s.Use24Hour;
        ShowSeconds.IsChecked = _s.ShowSeconds;
        InIsrael.IsChecked = _s.InIsrael;
        StartWithWindows.IsChecked = _s.StartWithWindows;

        // Advanced
        CalculatorBox.SelectedValue = _s.Calculator;
        if (CalculatorBox.SelectedIndex < 0) CalculatorBox.SelectedIndex = 0;
        UseElevation.IsChecked = _s.UseElevation;
        AstroChatzos.IsChecked = _s.UseAstronomicalChatzos;
        CandleOffset.Text = _s.CandleLightingOffset.ToString(CultureInfo.InvariantCulture);
        AmudeiHoraah.IsChecked = _s.AmudeiHoraah;
        ShabbosEndMinutes.Text = _s.ShabbosEndMinutes.ToString(CultureInfo.InvariantCulture);
        ShowKiddushLevana.IsChecked = _s.ShowKiddushLevana;
        KiddushLevanaStartBox.SelectedValue = _s.KiddushLevanaStart.ToString();
        if (KiddushLevanaStartBox.SelectedIndex < 0) KiddushLevanaStartBox.SelectedIndex = 0;
        KiddushLevanaEndBox.SelectedValue = _s.KiddushLevanaEnd.ToString();
        if (KiddushLevanaEndBox.SelectedIndex < 0) KiddushLevanaEndBox.SelectedIndex = 0;
        ShowDafYomi.IsChecked = _s.ShowDafYomi;
        var libVersion = typeof(Kosher.Zmanim.ComprehensiveZmanimCalendar).Assembly.GetName().Version;
        AboutText.Text = Loc.F("Calculations by Kosher.Zmanim {0} ({1} zmanim available). Zmanim are calculated, not a psak; check with your rav.",
            libVersion?.ToString(3), ZmanCatalog.All.Count);
        VersionText.Text = Loc.F("Version {0}", typeof(App).Assembly.GetName().Version?.ToString(3));
        AppIcon.Source = LoadAppIcon();
    }

    /// <summary>The largest frame of the app icon, for the About tab.</summary>
    static ImageSource? LoadAppIcon()
    {
        try
        {
            using var s = Application.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"))?.Stream;
            if (s is null) return null;
            var decoder = new IconBitmapDecoder(s, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
            return decoder.Frames.OrderByDescending(f => f.PixelWidth).First();
        }
        catch { return null; }
    }

    void Link_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string url })
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { /* no browser or Store app to open it */ }
        }
    }

    void SelectZone(TimeZoneInfo tz)
    {
        foreach (TimeZoneInfo z in ManualTz.Items)
            if (z.Id == tz.Id || (tz.HasIanaId && TimeZoneInfo.TryConvertIanaIdToWindowsId(tz.Id, out var w) && w == z.Id))
            { ManualTz.SelectedItem = z; return; }
    }

    void LoadZmanim()
    {
        var loc = App.Current.Location;
        var times = loc is null
            ? new Dictionary<string, DateTimeOffset?>()
            : ZmanimService.Compute(ZmanimService.Today(loc), loc, _s, ZmanCatalog.All)
                .ToDictionary(r => r.Def.Id, r => r.Time);

        var visible = _s.VisibleZmanim.ToHashSet();
        _rows = ZmanCatalog.All.Select(z =>
        {
            times.TryGetValue(z.Id, out var t);
            var row = new ZmanSettingRow
            {
                Def = z,
                TodayTime = loc is null ? "" : ZmanimService.FormatTime(t, _s),
                SortTime = t,
                Show = visible.Contains(z.Id),
                Remind = _s.Reminders.ContainsKey(z.Id),
                Minutes = (_s.Reminders.TryGetValue(z.Id, out var m) ? m : _s.DefaultReminderMinutes).ToString(CultureInfo.InvariantCulture),
            };
            row.PropertyChanged += Row_PropertyChanged;
            return row;
        })
        // Chronological order (like a luach), zmanim without a time today at the end.
        .OrderBy(r => r.SortTime.HasValue ? 0 : 1)
        .ThenBy(r => r.SortTime)
        .ThenBy(r => r.Name)
        .ToList();

        ZmanimList.ItemsSource = _rows;
        _view = CollectionViewSource.GetDefaultView(_rows);
        _view.Filter = FilterRow;
    }

    void Row_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (sender is ZmanSettingRow row && e.PropertyName == nameof(ZmanSettingRow.Remind) && row.Remind)
        {
            // Turning on a reminder for a hidden zman is fine, but usually you want to see it too.
            if (!row.Show) row.Show = true;
        }
        if (sender is ZmanSettingRow { Def.Id: "ZYTzais13Point5Zmanis", Show: true } && e.PropertyName == nameof(ZmanSettingRow.Show))
            MessageBox.Show(this,
                Loc.T("Do NOT use Tzais 13.5 Zmanis for the end of Shabbos or Yom Tov. It is the earliest nightfall, for the end of the day during the week. For Motzei Shabbos and Yom Tov, use \"Tzais Shabbos\" or \"Tzais Shabbos Amudei Horaah\"."),
                Loc.T("Not for the end of Shabbos"), MessageBoxButton.OK, MessageBoxImage.Warning);
        if (e.PropertyName is nameof(ZmanSettingRow.Remind) or nameof(ZmanSettingRow.Minutes))
            UpdateReminderSummary();
    }

    bool FilterRow(object o)
    {
        var r = (ZmanSettingRow)o;
        if (OnlySelected.IsChecked == true && !r.Show && !r.Remind) return false;
        var q = ZmanSearch.Text.Trim();
        if (q.Length == 0) return true;
        // Search ignores punctuation such as the quote in GR"A, and accents such as the dot in Ḥatzot.
        static string Norm(string s) => new string(s.Normalize(System.Text.NormalizationForm.FormD)
            .Where(char.IsLetterOrDigit).ToArray()).ToLowerInvariant();
        var nq = Norm(q);
        var d = r.Def;
        return new[] { d.EnglishName, d.HebrewName, d.SephardiEnglishName, d.SephardiHebrewName }.Any(n => Norm(n).Contains(nq))
               || d.Id.Contains(q, StringComparison.OrdinalIgnoreCase);
    }

    void ZmanFilter_Changed(object sender, RoutedEventArgs e) => _view?.Refresh();

    void ResetZmanim_Click(object sender, RoutedEventArgs e)
    {
        var defaults = AppSettings.DefaultZmanim.ToHashSet();
        var reminders = AppSettings.DefaultReminders();
        foreach (var r in _rows)
        {
            r.Show = defaults.Contains(r.Def.Id);
            r.Remind = reminders.ContainsKey(r.Def.Id);
            r.Minutes = (reminders.TryGetValue(r.Def.Id, out var m) ? m : _s.DefaultReminderMinutes).ToString(CultureInfo.InvariantCulture);
        }
    }

    // ================= Location =================

    void Mode_Changed(object sender, RoutedEventArgs e)
    {
        if (!IsInitialized) return;
        UpdateModePanels();
    }

    void UpdateModePanels()
    {
        DevicePanel.IsEnabled = ModeDevice.IsChecked == true;
        ChosenPanel.IsEnabled = ModeChosen.IsChecked == true;
        ManualPanel.IsEnabled = ModeManual.IsChecked == true;
        DevicePanel.Opacity = DevicePanel.IsEnabled ? 1 : 0.5;
        ChosenPanel.Opacity = ChosenPanel.IsEnabled ? 1 : 0.5;
        ManualPanel.Opacity = ManualPanel.IsEnabled ? 1 : 0.5;
    }

    void UpdateDeviceStatus(string? error = null)
    {
        if (error is not null) DeviceStatus.Text = error;
        else if (_deviceLoc is null) DeviceStatus.Text = Loc.T("Not located yet.");
        else
            DeviceStatus.Text = Loc.F("Last location: {0} ({1:0.####}, {2:0.####}, {3:0} m)",
                _deviceLoc.DisplayName, _deviceLoc.Latitude, _deviceLoc.Longitude, _deviceLoc.Elevation);
    }

    async void LocateNow_Click(object sender, RoutedEventArgs e)
    {
        LocateButton.IsEnabled = false;
        DeviceStatus.Text = Loc.T("Getting your location…");
        try
        {
            _deviceLoc = await LocationService.GetDeviceLocationAsync(_deviceLoc);
            UpdateDeviceStatus();
        }
        catch (Exception ex)
        {
            UpdateDeviceStatus(ex is InvalidOperationException ? ex.Message : Loc.F("Couldn't get your location: {0}", ex.Message));
        }
        finally { LocateButton.IsEnabled = true; }
    }

    void UpdateChosenText()
    {
        ChosenCurrent.Text = _chosenLoc is null
            ? Loc.T("No location chosen yet.")
            : Loc.F("Selected: {0} ({1:0.####}, {2:0.####}, {3:0} m, {4})",
                _chosenLoc.DisplayName, _chosenLoc.Latitude, _chosenLoc.Longitude, _chosenLoc.Elevation, _chosenLoc.TimeZoneId);
    }

    void SearchBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter) Search_Click(sender, e);
    }

    async void Search_Click(object sender, RoutedEventArgs e)
    {
        var q = SearchBox.Text.Trim();
        if (q.Length < 2) return;
        SearchButton.IsEnabled = false;
        SearchStatus.Visibility = Visibility.Visible;
        SearchStatus.Text = Loc.T("Searching…");
        try
        {
            var results = await LocationService.SearchAsync(q);
            SearchResults.ItemsSource = results;
            SearchStatus.Text = Loc.T(results.Count == 0 ? "No places found. Try a different spelling, or enter coordinates below." : "Pick a place:");
        }
        catch (Exception ex)
        {
            SearchStatus.Text = Loc.F("Search failed (are you online?): {0}", ex.Message);
        }
        finally { SearchButton.IsEnabled = true; }
    }

    void SearchResults_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (SearchResults.SelectedItem is PlaceResult p)
        {
            _chosenLoc = p.Location.Clone();
            UpdateChosenText();
        }
    }

    void CopyCurrent_Click(object sender, RoutedEventArgs e)
    {
        var loc = App.Current.Location;
        if (loc is null) return;
        ManualName.Text = loc.Name;
        ManualLat.Text = loc.Latitude.ToString(CultureInfo.InvariantCulture);
        ManualLon.Text = loc.Longitude.ToString(CultureInfo.InvariantCulture);
        ManualElev.Text = loc.Elevation.ToString("0.#", CultureInfo.InvariantCulture);
        SelectZone(loc.GetTimeZone());
    }

    LocationInfo? ReadManual(out string? error)
    {
        error = null;
        static bool Parse(string s, out double v) =>
            double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ||
            double.TryParse(s.Trim(), NumberStyles.Float, CultureInfo.CurrentCulture, out v);

        if (!Parse(ManualLat.Text, out var lat) || lat is < -90 or > 90) { error = Loc.T("Latitude must be between -90 and 90."); return null; }
        if (!Parse(ManualLon.Text, out var lon) || lon is < -180 or > 180) { error = Loc.T("Longitude must be between -180 and 180."); return null; }
        if (!Parse(string.IsNullOrWhiteSpace(ManualElev.Text) ? "0" : ManualElev.Text, out var elev) || elev < -500 || elev > 9000)
        { error = Loc.T("Elevation must be in meters (0 to 9000)."); return null; }
        if (ManualTz.SelectedItem is not TimeZoneInfo tz) { error = Loc.T("Pick a time zone."); return null; }

        return new LocationInfo
        {
            Name = ManualName.Text.Trim(),
            Latitude = lat,
            Longitude = lon,
            Elevation = Math.Max(0, elev),
            TimeZoneId = tz.Id,
        };
    }

    // ================= Reminders =================

    void UpdateReminderSummary()
    {
        if (_loading && _rows.Count == 0) return;
        var on = _rows.Where(r => r.Remind).ToList();
        ReminderSummary.Text = on.Count == 0
            ? Loc.T("No reminders yet. Turn on the bell next to a zman in the Zmanim tab.")
            : string.Join("\n", on.Select(r => Loc.F("• {0}: {1} min before", r.Name, r.MinutesValue)));
    }

    void ApplyDefaultToAll_Click(object sender, RoutedEventArgs e)
    {
        if (!int.TryParse(DefaultMinutes.Text, out var m) || m < 0) return;
        foreach (var r in _rows.Where(r => r.Remind)) r.Minutes = m.ToString(CultureInfo.InvariantCulture);
        UpdateReminderSummary();
    }

    void GoToZmanim_Click(object sender, RoutedEventArgs e) => SelectTab("Zmanim");

    void TestNotification_Click(object sender, RoutedEventArgs e) =>
        ShowTestNotification();

    static void ShowTestNotification()
    {
        var name = ZmanCatalog.ById["GetSofZmanShmaGRA"].Name;
        App.Current.ShowNotification(name, Loc.F("{0} is in 15 minutes (this is a test).", name));
    }

    // ================= Save =================

    void Save_Click(object sender, RoutedEventArgs e)
    {
        var mode = ModeChosen.IsChecked == true ? LocationMode.Chosen
                 : ModeManual.IsChecked == true ? LocationMode.Manual
                 : LocationMode.Device;

        ManualError.Text = "";
        var manual = ReadManual(out var manualError);
        if (mode == LocationMode.Manual && manual is null)
        {
            SelectTab("Location");
            ManualError.Text = manualError;
            return;
        }
        if (mode == LocationMode.Chosen && _chosenLoc is null)
        {
            SelectTab("Location");
            SearchStatus.Visibility = Visibility.Visible;
            SearchStatus.Text = Loc.T("Search for a place and pick it from the list.");
            return;
        }

        _s.LocationMode = mode;
        _s.ChosenLocation = _chosenLoc;
        if (manual is not null) _s.ManualLocation = manual;
        _s.LastDeviceLocation = _deviceLoc;

        // Keep the user's order for zmanim already chosen; new ones are appended.
        var nowVisible = _rows.Where(r => r.Show).Select(r => r.Def.Id).ToHashSet();
        _s.VisibleZmanim = _s.VisibleZmanim.Where(nowVisible.Contains)
            .Concat(nowVisible.Except(_s.VisibleZmanim)).ToList();
        _s.Reminders = _rows.Where(r => r.Remind).ToDictionary(r => r.Def.Id, r => r.MinutesValue);

        _s.RemindersEnabled = RemindersEnabled.IsChecked == true;
        if (int.TryParse(DefaultMinutes.Text, out var dm) && dm >= 0) _s.DefaultReminderMinutes = Math.Min(dm, 24 * 60);

        _s.Theme = ThemeLight.IsChecked == true ? ThemeChoice.Light : ThemeDark.IsChecked == true ? ThemeChoice.Dark : ThemeChoice.System;
        _s.Language = LangHebrew.IsChecked == true ? AppLanguage.Hebrew : LangEnglish.IsChecked == true ? AppLanguage.English : AppLanguage.System;
        _s.Use24Hour = Use24Hour.IsChecked == true;
        _s.ShowSeconds = ShowSeconds.IsChecked == true;
        _s.InIsrael = InIsrael.IsChecked == true;
        _s.StartWithWindows = StartWithWindows.IsChecked == true;

        _s.Calculator = CalculatorBox.SelectedValue as string ?? "NOAA";
        _s.UseElevation = UseElevation.IsChecked == true;
        _s.UseAstronomicalChatzos = AstroChatzos.IsChecked == true;
        _s.ShowKiddushLevana = ShowKiddushLevana.IsChecked == true;
        if (Enum.TryParse<KiddushLevanaStart>(KiddushLevanaStartBox.SelectedValue as string, out var kls)) _s.KiddushLevanaStart = kls;
        if (Enum.TryParse<KiddushLevanaEnd>(KiddushLevanaEndBox.SelectedValue as string, out var kle)) _s.KiddushLevanaEnd = kle;
        _s.ShowDafYomi = ShowDafYomi.IsChecked == true;
        _s.NameStyle = NamesSephardi.IsChecked == true ? ZmanNameStyle.Sephardi : ZmanNameStyle.Ashkenazi;
        if (double.TryParse(CandleOffset.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var co) && co is >= 0 and <= 120)
            _s.CandleLightingOffset = co;
        _s.AmudeiHoraah = AmudeiHoraah.IsChecked == true;
        if (double.TryParse(ShabbosEndMinutes.Text, NumberStyles.Float, CultureInfo.InvariantCulture, out var se) && se is >= 0 and <= 180)
            _s.ShabbosEndMinutes = se;

        App.Current.SaveSettings(_s);
        Close();
    }

    void Cancel_Click(object sender, RoutedEventArgs e) => Close();
}
