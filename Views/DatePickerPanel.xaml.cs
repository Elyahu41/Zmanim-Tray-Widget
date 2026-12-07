using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Kosher.Zmanim.HebrewCalendar;
using ZmanimTray.Services;

namespace ZmanimTray.Views;

/// <summary>
/// A month to pick a day from, shown either as a Gregorian or a Hebrew month. Each day also shows
/// its date in the other calendar. Labels follow the app's language.
/// </summary>
public partial class DatePickerPanel : UserControl
{
    static bool _hebrewMode;            // remembered between openings

    DateOnly _today, _selected;
    DateOnly _gregorianMonth;           // first day of the Gregorian month shown
    int _hebrewYear, _hebrewMonth;      // the Hebrew month shown

    static HebrewDateFormatter _he => CalendarNames.Hebrew;
    static HebrewDateFormatter _en => CalendarNames.English;

    public event Action<DateOnly>? DateChosen;
    public event Action? Cancelled;

    public DatePickerPanel()
    {
        InitializeComponent();
        GregorianModeText.Text = Loc.T("Gregorian");
        HebrewModeText.Text = Loc.T("Hebrew");
        TodayText.Text = Loc.T("Today");
        CloseText.Text = Loc.T("Cancel");
        PrevMonth.ToolTip = Loc.T("Previous month");
        NextMonth.ToolTip = Loc.T("Next month");
        if (Loc.IsHebrew)
        {
            // Right to left: "previous" is on the right, so its arrow points right.
            PrevMonth.Content = "";
            NextMonth.Content = "";
        }

        // Week starts on Sunday, as in a Jewish calendar.
        foreach (var name in Loc.Culture.DateTimeFormat.ShortestDayNames)
            DayNames.Children.Add(new TextBlock
            {
                Text = name, FontSize = 11, HorizontalAlignment = HorizontalAlignment.Center,
                Foreground = (Brush)FindResource("TextSecondary"),
            });
    }

    /// <summary>Shows the month of <paramref name="selected"/>, in the calendar used last time.</summary>
    public void Open(DateOnly selected, DateOnly today)
    {
        _today = today;
        _selected = selected;
        ShowMonthOf(selected);
    }

    /// <summary>Moves a month back (-1) or forward (+1).</summary>
    public void Shift(int months)
    {
        if (_hebrewMode)
        {
            var jd = new JewishDate(_hebrewYear, _hebrewMonth, 1);
            if (months > 0) jd.PlusMonths(months); else jd.MinusMonths(-months);
            (_hebrewYear, _hebrewMonth) = (jd.JewishYear, jd.JewishMonth);
        }
        else
        {
            _gregorianMonth = _gregorianMonth.AddMonths(months);
        }
        Render();
    }

    void ShowMonthOf(DateOnly date)
    {
        _gregorianMonth = new DateOnly(date.Year, date.Month, 1);
        var jd = new JewishDate(date);
        (_hebrewYear, _hebrewMonth) = (jd.JewishYear, jd.JewishMonth);
        Render();
    }

    /// <summary>A day in the middle of what is shown, to keep the place when switching calendars.</summary>
    DateOnly ShownAnchor()
    {
        var first = _hebrewMode ? new JewishDate(_hebrewYear, _hebrewMonth, 1).LocalDate : _gregorianMonth;
        var last = _hebrewMode
            ? first.AddDays(new JewishDate(_hebrewYear, _hebrewMonth, 1).GetDaysInJewishMonth() - 1)
            : _gregorianMonth.AddMonths(1).AddDays(-1);
        return _selected >= first && _selected <= last ? _selected : first.AddDays(14);
    }

    void Render()
    {
        var accent = (Brush)FindResource("Accent");
        var soft = (Brush)FindResource("AccentSoft");
        var primary = (Brush)FindResource("TextPrimary");
        var secondary = (Brush)FindResource("TextSecondary");

        SetMode(GregorianMode, !_hebrewMode);
        SetMode(HebrewMode, _hebrewMode);

        DateOnly first;
        int days;
        if (_hebrewMode)
        {
            var jd = new JewishDate(_hebrewYear, _hebrewMonth, 1);
            first = jd.LocalDate;
            days = jd.GetDaysInJewishMonth();
            MonthTitle.Text = Loc.IsHebrew
                ? _he.FormatMonth(jd) + " " + _he.FormatHebrewNumber(_hebrewYear)
                : _en.FormatMonth(jd) + " " + _hebrewYear;
        }
        else
        {
            first = _gregorianMonth;
            days = DateTime.DaysInMonth(first.Year, first.Month);
            MonthTitle.Text = first.ToString("MMMM yyyy", Loc.Culture);
        }

        Days.Children.Clear();
        int lead = (int)first.DayOfWeek;
        for (int i = 0; i < lead; i++) Days.Children.Add(new Border());
        for (int d = 0; d < days; d++)
        {
            var date = first.AddDays(d);
            var jd = new JewishDate(date);
            string main, small;
            if (_hebrewMode)
            {
                main = HebrewDay(jd);
                small = date.Day == 1 ? date.ToString("MMM", Loc.Culture) : date.Day.ToString(Loc.Culture);
            }
            else
            {
                main = date.Day.ToString(Loc.Culture);
                small = jd.JewishDayOfMonth == 1 ? (Loc.IsHebrew ? _he : _en).FormatMonth(jd) : HebrewDay(jd);
            }

            bool isSelected = date == _selected, isToday = date == _today;
            var cell = new Button
            {
                Style = (Style)FindResource("Cell"),
                Height = 38,
                Margin = new Thickness(1),
                Background = isSelected ? soft : Brushes.Transparent,
                BorderBrush = isToday ? accent : Brushes.Transparent,
                ToolTip = Loc.IsHebrew
                    ? date.ToString("dddd, d בMMMM yyyy", Loc.Culture) + " · " + _he.Format(jd)
                    : date.ToString("dddd, MMMM d, yyyy", Loc.Culture) + " · " + _en.Format(jd),
                Content = new StackPanel
                {
                    Children =
                    {
                        new TextBlock
                        {
                            Text = main, FontSize = 13, HorizontalAlignment = HorizontalAlignment.Center,
                            FontWeight = isSelected || isToday ? FontWeights.SemiBold : FontWeights.Normal,
                            Foreground = isSelected || isToday ? accent : primary,
                        },
                        new TextBlock
                        {
                            Text = small, FontSize = 9.5, HorizontalAlignment = HorizontalAlignment.Center,
                            Foreground = secondary,
                        },
                    },
                },
            };
            cell.Click += (_, _) => DateChosen?.Invoke(date);
            Days.Children.Add(cell);
        }
    }

    // In Hebrew, Hebrew days are letters (ט״ו); in English, numbers.
    string HebrewDay(JewishDate jd) =>
        Loc.IsHebrew ? _he.FormatHebrewNumber(jd.JewishDayOfMonth) : jd.JewishDayOfMonth.ToString(Loc.Culture);

    void SetMode(Button b, bool on)
    {
        b.Background = on ? (Brush)FindResource("WindowBg") : Brushes.Transparent;
        ((TextBlock)b.Content).FontWeight = on ? FontWeights.SemiBold : FontWeights.Normal;
        ((TextBlock)b.Content).Foreground = (Brush)FindResource(on ? "TextPrimary" : "TextSecondary");
    }

    void SwitchMode(bool hebrew)
    {
        if (_hebrewMode == hebrew) return;
        var anchor = ShownAnchor();
        _hebrewMode = hebrew;
        ShowMonthOf(anchor);
    }

    internal void UseHebrewCalendar(bool on) => SwitchMode(on);

    void GregorianMode_Click(object sender, RoutedEventArgs e) => SwitchMode(false);
    void HebrewMode_Click(object sender, RoutedEventArgs e) => SwitchMode(true);
    void PrevMonth_Click(object sender, RoutedEventArgs e) => Shift(-1);
    void NextMonth_Click(object sender, RoutedEventArgs e) => Shift(1);
    void Today_Click(object sender, RoutedEventArgs e) => DateChosen?.Invoke(_today);
    void Close_Click(object sender, RoutedEventArgs e) => Cancelled?.Invoke();
}
