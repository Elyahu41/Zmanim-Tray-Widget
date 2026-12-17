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
    /// <summary>A tzais before Shabbos or Yom Tov ends: not the end of the day then.</summary>
    public bool IsDimmed { get; init; }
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
        _secondTimer.Tick += (_, _) =>
        {
            UpdateCountdown();
            if (App.Current.Location is { } l) RenderKiddushLevana(l, App.Current.Settings);
        };
        IsVisibleChanged += (_, _) => { if (IsVisible) _secondTimer.Start(); else _secondTimer.Stop(); };
        PreviewKeyDown += (_, e) =>
        {
            bool picking = PickerOpen;
            if (e.Key == Key.Escape) { if (picking) ClosePicker(); else HidePopup(); }
            else if (e.Key is Key.Left or Key.Right)
            {
                // The arrow pointing at "next" moves forward, in either direction of text:
                // a day, or a month while the calendar is open.
                bool forward = (e.Key == Key.Right) != Loc.IsHebrew;
                if (picking) DatePicker.Shift(forward ? 1 : -1);
                else { _dayOffset += forward ? 1 : -1; Render(); }
            }
            else if (e.Key == Key.Home && !picking) { _dayOffset = 0; Render(); }
        };
        DatePicker.DateChosen += date =>
        {
            ClosePicker();
            _dayOffset = date.DayNumber - TodayHere().DayNumber;
            Render();
        };
        DatePicker.Cancelled += ClosePicker;
        // The popup sits on the taskbar: when its height changes (calendar opened or closed), keep it there.
        SizeChanged += (_, _) => { if (IsVisible) PositionNearTray(); };
    }

    bool PickerOpen => DatePicker.Visibility == Visibility.Visible;

    DateOnly TodayHere() => App.Current.Location is { } loc ? ZmanimService.Today(loc) : DateOnly.FromDateTime(DateTime.Now);

    void OpenPicker()
    {
        var today = TodayHere();
        DatePicker.Open(today.AddDays(_dayOffset), today);
        DatePicker.Visibility = Visibility.Visible;
        NextCard.Visibility = Visibility.Collapsed;
        ListArea.Visibility = Visibility.Collapsed;
    }

    void ClosePicker()
    {
        if (!PickerOpen) return;
        DatePicker.Visibility = Visibility.Collapsed;
        ListArea.Visibility = Visibility.Visible;
        Render(); // shows the next-zman card again if there is one
    }

    // Used by the snapshot tool.
    internal void ShowPickerForSnapshot(bool hebrewCalendar)
    {
        if (!PickerOpen) OpenPicker();
        DatePicker.UseHebrewCalendar(hebrewCalendar);
    }

    void Calendar_Click(object sender, RoutedEventArgs e)
    {
        if (PickerOpen) ClosePicker(); else OpenPicker();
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
        DatePicker.Visibility = Visibility.Collapsed;
        ListArea.Visibility = Visibility.Visible;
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
        var daf = s.ShowDafYomi ? CalendarNames.DafYomi(date) : null;
        DafRow.Visibility = daf is null ? Visibility.Collapsed : Visibility.Visible;
        DafText.Text = daf is null ? "" : Loc.F("Daf Yomi: {0}", daf);

        if (loc is null)
        {
            LevanaRow.Visibility = Visibility.Collapsed;
            LocationText.Text = Loc.T(s.LocationMode == LocationMode.Device ? "Locating…" : "Choose a location");
            ZmanimList.ItemsSource = null;
            _nextTime = null;
            EmptyText.Visibility = Visibility.Visible;
            NextCard.Visibility = Visibility.Collapsed;
            return;
        }

        RenderKiddushLevana(loc, s);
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
        var shabbosEnds = results.Where(r => ZemanehYosef.IsShabbosEnd(r.Def.Id)).Max(r => r.Time);

        var rows = results.Select(r => new ZmanRow
        {
            Name = r.Def.Name,
            TimeText = ZmanimService.FormatTime(r.Time, s),
            IsPast = _dayOffset == 0 && r.Time is { } t && t <= now,
            IsDimmed = r.Time < shabbosEnds && r.Def.Id.Contains("Tzais", StringComparison.Ordinal) && !ZemanehYosef.IsShabbosEnd(r.Def.Id),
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
            NextCard.Visibility = PickerOpen ? Visibility.Collapsed : Visibility.Visible;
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

    /// <summary>
    /// One line under the date: when Kiddush Levana can next be said ("from …"), or, while it can be said,
    /// until when ("until …", in the accent colour). It is about now, so it only shows on today.
    /// </summary>
    void RenderKiddushLevana(LocationInfo loc, AppSettings s)
    {
        var now = DateTimeOffset.Now;
        var kl = _dayOffset == 0 ? ZmanimService.NextKiddushLevana(loc, s, now) : null;
        if (kl is null) { LevanaRow.Visibility = Visibility.Collapsed; return; }
        LevanaRow.Visibility = Visibility.Visible;

        var when = kl.IsOpen ? kl.End : kl.Start;
        var left = when - now;
        var relative = left.TotalDays >= 2
            ? Loc.F(kl.IsOpen ? "{0} days left" : "in {0} days", (int)Math.Floor(left.TotalDays))
            : ZmanimService.FormatCountdown(left);
        // When it lasts the whole night of the 15th, the exact time doesn't matter: name the night instead.
        var endText = kl.LastNight is { } night
            ? Loc.F("the night of {0}", FormatDate(night.ToDateTime(TimeOnly.MinValue)))
            : FormatDateTime(kl.End, s);
        var main = !kl.IsOpen ? CalendarNames.Levana("Kiddush Levana from {0}", FormatDateTime(kl.Start, s))
            : kl.LastNight is { } n ? CalendarNames.Levana("Kiddush Levana through the night of {0}", FormatDate(n.ToDateTime(TimeOnly.MinValue)))
            : CalendarNames.Levana("Kiddush Levana until {0}", endText);
        // One line; the Viewbox shrinks it to fit. If the moon has already set by the start time,
        // say so in the accent colour, right after the time it applies to.
        var moonSet = kl.IsOpen ? null : kl.MoonSetBeforeStart;
        LevanaText.Inlines.Clear();
        LevanaText.Inlines.Add(new System.Windows.Documents.Run(main));
        if (moonSet is { } ms)
            LevanaText.Inlines.Add(new System.Windows.Documents.Run(" " + Loc.F("(moon set {0})", TimeInText(ms, s)))
            {
                Foreground = (System.Windows.Media.Brush)FindResource("Accent"),
            });
        LevanaText.Inlines.Add(new System.Windows.Documents.Run(" · " + relative));
        LevanaText.Foreground = (System.Windows.Media.Brush)FindResource(kl.IsOpen ? "Accent" : "TextSecondary");
        LevanaText.FontWeight = kl.IsOpen ? FontWeights.SemiBold : FontWeights.Normal;
        var moonNote = moonSet is { } set
            ? "\n" + (kl.MoonRiseAfterStart is { } rise
                ? Loc.F("The moon has already set by then ({0}). It rises again at {1}.", TimeInText(set, s), FormatDateTime(rise, s))
                : Loc.F("The moon has already set by then ({0}).", TimeInText(set, s)))
            : "";
        // Both start times, whichever one the settings use.
        string DaysAfterMolad(int days) => FormatDateTime(TimeZoneInfo.ConvertTime(kl.Molad.AddDays(days), loc.GetTimeZone()), s);
        LevanaRow.ToolTip = CalendarNames.Levana("Kiddush Levana this month: from {0} until {1}.", FormatDateTime(kl.Start, s), endText) + moonNote
                            + "\n" + Loc.T("3 days after the molad") + ": " + DaysAfterMolad(3)
                            + "\n" + Loc.T("7 days after the molad") + ": " + DaysAfterMolad(7)
                            + "\n" + Loc.T(s.KiddushLevanaEnd switch
                            {
                                KiddushLevanaEnd.FifteenDays => "15 days after the molad",
                                KiddushLevanaEnd.WholeNightOf15th => "The whole night of the 15th (Rabbi Ovadia Yosef)",
                                _ => "Halfway to the next molad",
                            }) + ": " + endText;
        MoonLit.Data = MoonGeometry(kl.MoonAge(now), 6);
    }

    // Short dates for the Kiddush Levana line: "Sat, Dec 12" / "שבת, 12 בדצמבר" (without "יום", to keep the line short).
    static string FormatDate(DateTime t) => Loc.IsHebrew
        ? t.ToString("dddd, d בMMMM", Loc.Culture).Replace("יום ", "")
        : t.ToString("ddd, MMM d", Loc.Culture);
    static string FormatDate(DateTimeOffset t) => FormatDate(t.DateTime);

    /// <summary>A time to put inside a sentence; in Hebrew, kept in order with left-to-right marks.</summary>
    static string TimeInText(DateTimeOffset t, AppSettings s)
    {
        var time = ZmanimService.FormatTime(t, s).Replace(' ', ' ');
        return Loc.IsHebrew ? $"‎{time.TrimStart('‎')}‎" : time;
    }

    static string FormatDateTime(DateTimeOffset t, AppSettings s)
    {
        var date = FormatDate(t);
        var time = ZmanimService.FormatTime(t, s).Replace(' ', '\u00A0'); // never break "3:50 AM" apart
        // In a Hebrew sentence, left-to-right marks on both sides keep "3:50 AM" in order (WPF ignores embedding marks).
        return Loc.IsHebrew ? $"{date}, \u200E{time.TrimStart('\u200E')}\u200E" : $"{date}, {time}";
    }

    /// <summary>The lit part of the moon at this age, as seen from the northern hemisphere (waxing on the right).</summary>
    static System.Windows.Media.Geometry MoonGeometry(double age, double r)
    {
        const double month = 29.530594;
        var phase = age / month;                       // 0 new, 0.5 full
        var c = new Point(r, r);
        var terminator = new System.Windows.Media.EllipseGeometry(c, r * Math.Abs(Math.Cos(phase * 2 * Math.PI)), r);
        bool waxing = phase < 0.5;
        bool crescent = phase < 0.25 || phase > 0.75;
        // Half disk on the lit side.
        var half = new System.Windows.Media.PathGeometry();
        var fig = new System.Windows.Media.PathFigure { StartPoint = new Point(r, 0), IsClosed = true };
        fig.Segments.Add(new System.Windows.Media.ArcSegment(new Point(r, 2 * r), new Size(r, r), 0, false,
            waxing ? System.Windows.Media.SweepDirection.Clockwise : System.Windows.Media.SweepDirection.Counterclockwise, true));
        half.Figures.Add(fig);
        return new System.Windows.Media.CombinedGeometry(
            crescent ? System.Windows.Media.GeometryCombineMode.Exclude : System.Windows.Media.GeometryCombineMode.Union,
            half, terminator);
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
