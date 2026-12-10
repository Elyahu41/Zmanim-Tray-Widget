using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ZmanimTray.Models;
using ZmanimTray.Views;

namespace ZmanimTray;

/// <summary>
/// Developer tool: renders the popup and each settings tab to PNG files
/// (Zmanim.exe --snapshot &lt;folder&gt; [--dark] [--he] [--sephardi] [--location "Name|lat|lon|elevation|time zone"]).
/// Doesn't touch saved settings. The default location is Lakewood, NJ.
/// </summary>
static class Snapshot
{
    public static void Run(App app, string folder, bool dark, bool hebrew = false, bool sephardi = false, string? location = null)
    {
        Directory.CreateDirectory(folder);
        var s = new AppSettings { Theme = dark ? ThemeChoice.Dark : ThemeChoice.Light, StartWithWindows = false, Language = hebrew ? AppLanguage.Hebrew : AppLanguage.English, ShowDafYomi = true };
        if (sephardi)
        {
            // Sephardi names and Rabbi Ovadia Yosef's Kiddush Levana times.
            s.NameStyle = ZmanNameStyle.Sephardi;
            s.KiddushLevanaStart = KiddushLevanaStart.SevenDays;
            s.KiddushLevanaEnd = KiddushLevanaEnd.WholeNightOf15th;
        }
        var loc = new LocationInfo
        {
            Name = "Lakewood, New Jersey", Latitude = 40.0821, Longitude = -74.2097, Elevation = 20,
            TimeZoneId = "America/New_York",
        };
        if (location?.Split('|') is [var name, var lat, var lon, var elev, var tz])
            loc = new LocationInfo
            {
                Name = name, TimeZoneId = tz,
                Latitude = double.Parse(lat, System.Globalization.CultureInfo.InvariantCulture),
                Longitude = double.Parse(lon, System.Globalization.CultureInfo.InvariantCulture),
                Elevation = double.Parse(elev, System.Globalization.CultureInfo.InvariantCulture),
            };
        app.SetStateForSnapshot(s, loc);
        app.ApplyTheme();
        var suffix = (dark ? "-dark" : "") + (hebrew ? "-he" : "") + (sephardi ? "-sephardi" : "");

        var popup = new PopupWindow { Left = -5000, Top = -5000, ShowActivated = false };
        popup.Render();
        popup.Show();
        Save((FrameworkElement)popup.Content, Path.Combine(folder, $"popup{suffix}.png"));
        foreach (var hebrewCalendar in new[] { false, true })
        {
            popup.ShowPickerForSnapshot(hebrewCalendar);
            Save((FrameworkElement)popup.Content, Path.Combine(folder, $"picker-{(hebrewCalendar ? "hebrew" : "gregorian")}{suffix}.png"));
        }
        popup.Close();

        var settings = new SettingsWindow { Left = -5000, Top = -5000, ShowActivated = false, WindowStartupLocation = WindowStartupLocation.Manual };
        settings.OnlySelected.IsChecked = true; // show the chosen zmanim and their reminders
        settings.Show();
        foreach (var tab in new[] { "Zmanim", "Location", "Reminders", "General", "Advanced", "About" })
        {
            settings.SelectTab(tab);
            Save((FrameworkElement)settings.Content, Path.Combine(folder, $"settings-{tab.ToLowerInvariant()}{suffix}.png"),
                settings.Background);
        }
        // The ⓘ explanation of the first listed zman, as its popup shows it.
        if (settings.ZmanimList.Items.OfType<ZmanSettingRow>().FirstOrDefault(r => r.Info is not null) is { } infoRow)
        {
            var card = settings.InfoCard(infoRow);
            card.Width = 440;
            var host = new Window { Content = card, SizeToContent = SizeToContent.Height, Width = 440, Left = -5000, Top = -5000,
                                    ShowActivated = false, WindowStyle = WindowStyle.None, FlowDirection = settings.FlowDirection,
                                    // the real popup inherits the ⓘ button's icon font; the card must override it
                                    FontFamily = (FontFamily)settings.FindResource("IconFont") };
            host.Show();
            Save(card, Path.Combine(folder, $"settings-info{suffix}.png"));
            host.Close();
        }
        settings.Close();
        app.Shutdown();
    }

    /// <summary>Renders the element to a PNG. With no background the picture keeps transparency
    /// (the popup's rounded corners and shadow), which the Store screenshot script relies on.</summary>
    static void Save(FrameworkElement el, string path, Brush? background = null)
    {
        el.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
        el.UpdateLayout();
        el.Dispatcher.Invoke(DispatcherPriority.ApplicationIdle, () => { });
        const double scale = 1.5;
        var w = (int)Math.Ceiling(el.ActualWidth * scale);
        var h = (int)Math.Ceiling(el.ActualHeight * scale);
        var rtb = new RenderTargetBitmap(w, h, 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        var dv = new DrawingVisual();
        using (var ctx = dv.RenderOpen())
        {
            if (background is not null)
                ctx.DrawRectangle(background, null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
            // Right-to-left windows mirror their content at the window level; undo that for the picture.
            if (el.FlowDirection == FlowDirection.RightToLeft)
                ctx.PushTransform(new ScaleTransform(-1, 1, el.ActualWidth / 2, 0));
            ctx.DrawRectangle(new VisualBrush(el), null, new Rect(0, 0, el.ActualWidth, el.ActualHeight));
        }
        rtb.Render(dv);
        var enc = new PngBitmapEncoder();
        enc.Frames.Add(BitmapFrame.Create(rtb));
        using var fs = File.Create(path);
        enc.Save(fs);
    }
}
