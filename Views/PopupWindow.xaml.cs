using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Threading;
using ZmanimTray.Models;
using ZmanimTray.Services;

namespace ZmanimTray.Views;

public sealed class ZmanRow
{
    public required string Name { get; init; }
    public required string TimeText { get; init; }
    public bool IsPast { get; init; }
    public bool IsNext { get; init; }
    public int? ReminderMinutes { get; init; }
    public Visibility ReminderVisibility => ReminderMinutes is null ? Visibility.Collapsed : Visibility.Visible;
    public string? ReminderTip => ReminderMinutes is { } m ? Loc.F("Reminder {0} min before", m) : null;
}

public partial class PopupWindow : Window
{
    int _dayOffset;
    int _scrolledDay = int.MinValue;   // day offset the list was last scrolled for
    int _scrolledNextIndex = -1;        // index of the highlighted row when we last scrolled
    DateTimeOffset? _nextTime;
    readonly DispatcherTimer _secondTimer = new() { Interval = TimeSpan.FromSeconds(1) };

    public event Action? Hidden;

    public PopupWindow()
    {
        InitializeComponent();
        Icon = IconFactory.CreateImageSource(32);
        Loc.Apply(this);
        if (Loc.IsHebrew)
        {
            // Right-to-left: "previous" sits on the right, so its arrow points right.
            PrevDayButton.Content = "\uE76C";
            NextDayButton.Content = "\uE76B";
        }
        App.Current.DataChanged += () => { if (IsVisible) Render(); };
        Deactivated += (_, _) => HidePopup();
        _secondTimer.Tick += (_, _) => UpdateCountdown();
        IsVisibleChanged += (_, _) => { if (IsVisible) _secondTimer.Start(); else _secondTimer.Stop(); };
        PreviewKeyDown += (_, e) =>
        {
            if (e.Key == Key.Escape) HidePopup();
            else if (e.Key is Key.Left or Key.Right)
            {
                // The arrow pointing at "next day" moves forward, in either direction of text.
                bool forward = (e.Key == Key.Right) != Loc.IsHebrew;
                _dayOffset += forward ? 1 : -1;
                Render();
            }
            else if (e.Key == Key.Home) { _dayOffset = 0; Render(); }
        };
    }

    void HidePopup()
    {
        if (!IsVisible) return;
        Hide();
        Hidden?.Invoke();
    }

    public void GoToToday()
    {
        _dayOffset = 0;
        if (IsVisible) Render();
    }

    public void ShowNearTray()
    {
        _dayOffset = 0;
        _scrolledDay = int.MinValue; // always re-scroll to the next zman when opened
        Render();
        Opacity = 0; // avoid a flash at the default position before we know our size
        Show();
        UpdateLayout();
        ScrollToRow(_scrolledNextIndex); // before it becomes visible, so the list doesn't jump
        PositionNearTray();
        Opacity = 1;
        Activate();
        Focus();
    }

    /// <summary>Places the popup in the corner of the work area next to the taskbar.</summary>
    void PositionNearTray()
    {
        var screen = System.Windows.Forms.Screen.FromPoint(System.Windows.Forms.Cursor.Position);
        var wa = screen.WorkingArea;
        var b = screen.Bounds;
        var source = PresentationSource.FromVisual(this);
        double sx = source?.CompositionTarget?.TransformFromDevice.M11 ?? 1;
        double sy = source?.CompositionTarget?.TransformFromDevice.M22 ?? 1;

        double waLeft = wa.Left * sx, waTop = wa.Top * sy, waRight = wa.Right * sx, waBottom = wa.Bottom * sy;
        // Window has a 14px transparent margin for the shadow; let it overlap the edges slightly.
        const double inset = 2;

        bool taskbarTop = wa.Top > b.Top;
        bool taskbarLeft = wa.Left > b.Left;

        Left = taskbarLeft ? waLeft - inset : waRight - ActualWidth + inset;
        Top = taskbarTop ? waTop - inset : waBottom - ActualHeight + inset;
    }

    internal void Render()
    {
        var app = App.Current;
        var s = app.Settings;
        var loc = app.Location;

        StatusText.Text = app.Status;
        StatusText.Foreground = (System.Windows.Media.Brush)FindResource(app.StatusIsError ? "ErrorText" : "TextSecondary");
        StatusText.ToolTip = app.Status;

        var tzToday = loc is null ? DateOnly.FromDateTime(DateTime.Now) : ZmanimService.Today(loc);
        var date = tzToday.AddDays(_dayOffset);

        var culture = Loc.Culture;
        DayName.Text = _dayOffset switch
        {
            0 => Loc.T("TODAY"),
            1 => Loc.T("TOMORROW"),
            -1 => Loc.T("YESTERDAY"),
            _ => date.ToString("dddd", culture).ToUpper(culture),
        };
        bool near = _dayOffset is >= -1 and <= 1;
        GregorianDate.Text = Loc.IsHebrew
            ? date.ToString(near ? "dddd, d בMMMM" : "d בMMMM yyyy", culture)
            : date.ToString(near ? "dddd, MMMM d" : "MMMM d, yyyy", culture);
        TodayButton.Visibility = _dayOffset == 0 ? Visibility.Collapsed : Visibility.Visible;

        // The Hebrew date starts at sunset: on today, after sunset show the next day's date with a moon.
        var hebrewDate = date;
        var afterSunset = _dayOffset == 0 && loc is not null
                          && ZmanimService.Sunset(date, loc, s) is { } sunset && DateTimeOffset.Now >= sunset;
        if (afterSunset)
        {
            hebrewDate = date.AddDays(1);
            MoonIcon.ToolTip = Loc.F("After sunset ({0}), so the Hebrew date is already the next day.",
                ZmanimService.FormatTime(ZmanimService.Sunset(date, loc!, s), s));
        }
        MoonIcon.Visibility = afterSunset ? Visibility.Visible : Visibility.Collapsed;
        // In Hebrew only the Hebrew date is shown; in English, the moon replaces the "·" between the two.
        HebrewDateEn.Visibility = Loc.IsHebrew ? Visibility.Collapsed : Visibility.Visible;
        DateSeparator.Visibility = Loc.IsHebrew || afterSunset ? Visibility.Collapsed : Visibility.Visible;

        var (en, he, extra) = ZmanimService.HebrewDate(hebrewDate, s);
        HebrewDateEn.Text = en;
        HebrewDateHe.Text = he;
        ExtraInfo.Text = extra;
        ExtraInfo.Visibility = string.IsNullOrWhiteSpace(extra) ? Visibility.Collapsed : Visibility.Visible;

        if (loc is null)
        {
            LocationText.Text = Loc.T(s.LocationMode == LocationMode.Device ? "Locating…" : "Choose a location");
            ZmanimList.ItemsSource = null;
            _nextTime = null;
            EmptyText.Visibility = Visibility.Visible;
            NextCard.Visibility = Visibility.Collapsed;
            return;
        }

        EmptyText.Visibility = Visibility.Collapsed;
        LocationText.Text = loc.DisplayName;
        LocationButton.ToolTip = s.LocationMode switch
        {
            LocationMode.Device => Loc.T("Using this device's location · click to change"),
            _ => Loc.T("Chosen location · click to change"),
        };

        var now = DateTimeOffset.Now;
        var results = ZmanimService.ComputeVisible(date, loc, s);
        var next = app.NextZman();

        var rows = results.Select(r => new ZmanRow
        {
            Name = r.Def.Name,
            TimeText = ZmanimService.FormatTime(r.Time, s),
            IsPast = _dayOffset == 0 && r.Time is { } t && t <= now,
            IsNext = next is not null && r.Def.Id == next.Def.Id && r.Time == next.Time,
            ReminderMinutes = s.RemindersEnabled && s.Reminders.TryGetValue(r.Def.Id, out var m) ? m : null,
        }).ToList();
        ZmanimList.ItemsSource = rows;

        // Scroll when the popup opens, the day changes, or the highlighted zman moves on,
        // but leave the user's own scrolling alone otherwise.
        int nextIndex = rows.FindIndex(r => r.IsNext);
        if (_scrolledDay != _dayOffset || _scrolledNextIndex != nextIndex)
        {
            _scrolledDay = _dayOffset;
            _scrolledNextIndex = nextIndex;
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => ScrollToRow(nextIndex));
        }

        if (next?.Time is { } nt)
        {
            NextCard.Visibility = Visibility.Visible;
            NextName.Text = next.Def.Name;
            var isTomorrow = ZmanimService.Today(loc) != DateOnly.FromDateTime(nt.DateTime);
            NextTime.Text = (isTomorrow ? Loc.T("Tomorrow ") : "") + ZmanimService.FormatTime(nt, s);
            _nextTime = nt;
            UpdateCountdown();
        }
        else
        {
            _nextTime = null;
            NextCard.Visibility = Visibility.Collapsed;
        }
    }

    void UpdateCountdown()
    {
        if (_nextTime is not { } nt) return;
        var left = nt - DateTimeOffset.Now;
        if (left <= TimeSpan.Zero) { Render(); return; } // the zman arrived: move on to the next one
        NextCountdown.Text = ZmanimService.FormatCountdown(left);
    }

    /// <summary>Brings the row into view (centred) if it is hidden; row -1 means scroll to the top.</summary>
    void ScrollToRow(int index)
    {
        if (index < 0) { ZmanimScroll.ScrollToTop(); return; }
        if (ZmanimList.ItemContainerGenerator.ContainerFromIndex(index) is not FrameworkElement row) return;
        var top = row.TransformToAncestor(ZmanimScroll).Transform(new Point(0, 0)).Y;
        var bottom = top + row.ActualHeight;
        if (top >= 0 && bottom <= ZmanimScroll.ViewportHeight) return; // already visible
        var target = ZmanimScroll.VerticalOffset + top - (ZmanimScroll.ViewportHeight - row.ActualHeight) / 2;
        ZmanimScroll.ScrollToVerticalOffset(Math.Max(0, target));
    }

    void PrevDay_Click(object sender, RoutedEventArgs e) { _dayOffset--; Render(); }
    void NextDay_Click(object sender, RoutedEventArgs e) { _dayOffset++; Render(); }
    void Today_Click(object sender, RoutedEventArgs e) { _dayOffset = 0; Render(); }

    async void Refresh_Click(object sender, RoutedEventArgs e)
    {
        RefreshButton.IsEnabled = false;
        StatusText.Text = App.Current.Settings.LocationMode == LocationMode.Device ? Loc.T("Getting location…") : Loc.T("Refreshing…");
        await App.Current.RefreshAsync();
        RefreshButton.IsEnabled = true;
    }

    void Settings_Click(object sender, RoutedEventArgs e) => App.Current.ShowSettings();
    void LocationButton_Click(object sender, RoutedEventArgs e) => App.Current.ShowSettings("Location");
}
