using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace ZmanimTray.Services;

/// <summary>Whether the app runs as an installed MSIX package (Store install) or as a plain exe.</summary>
public static class PackageInfo
{
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    static extern int GetCurrentPackageFullName(ref int length, System.Text.StringBuilder? name);

    const int AppModelErrorNoPackage = 15700;

    public static bool IsPackaged { get; } = DetectPackaged();

    static bool DetectPackaged()
    {
        try
        {
            int len = 0;
            return GetCurrentPackageFullName(ref len, null) != AppModelErrorNoPackage;
        }
        catch { return false; }
    }

    /// <summary>True when Windows started the packaged app at sign-in through its startup task.</summary>
    public static bool LaunchedByStartupTask()
    {
        if (!IsPackaged) return false;
        try
        {
            var args = Windows.ApplicationModel.AppInstance.GetActivatedEventArgs();
            return args?.Kind == Windows.ApplicationModel.Activation.ActivationKind.StartupTask;
        }
        catch { return false; }
    }
}

public static class StartupManager
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    const string ValueName = "ZmanimTray";
    /// <summary>Must match the TaskId in Packaging\AppxManifest.xml.</summary>
    const string StartupTaskId = "ZmanimStartup";

    /// <summary>
    /// Turns "start with Windows" on or off: through the MSIX startup task when packaged,
    /// otherwise through the HKCU Run key.
    /// </summary>
    public static async void Apply(bool enabled)
    {
        if (PackageInfo.IsPackaged)
        {
            try
            {
                var task = await Windows.ApplicationModel.StartupTask.GetAsync(StartupTaskId);
                if (enabled && task.State == Windows.ApplicationModel.StartupTaskState.Disabled)
                    await task.RequestEnableAsync(); // no effect if the user turned it off in Task Manager or Settings
                else if (!enabled && task.State == Windows.ApplicationModel.StartupTaskState.Enabled)
                    task.Disable();
            }
            catch { /* not fatal */ }
            return;
        }

        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null) return;
            if (enabled && Environment.ProcessPath is { } exe)
                key.SetValue(ValueName, $"\"{exe}\" --background");
            else if (key.GetValue(ValueName) is not null)
                key.DeleteValue(ValueName);
        }
        catch { /* not fatal */ }
    }
}

public static class ThemeDetector
{
    public static bool SystemUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is not int v || v != 0;
        }
        catch { return true; }
    }

    public static bool TaskbarUsesLightTheme()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("SystemUsesLightTheme") is int v && v != 0;
        }
        catch { return false; }
    }
}

/// <summary>Draws the sun icon used for the tray and the windows.</summary>
public static class IconFactory
{
    [DllImport("user32.dll")] static extern bool DestroyIcon(IntPtr handle);

    public static Bitmap DrawSun(int size)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(Color.Transparent);

        float c = size / 2f;
        var gold = Color.FromArgb(255, 232, 163, 23);
        var deep = Color.FromArgb(255, 201, 120, 18);

        // rays
        using (var pen = new Pen(gold, Math.Max(1.5f, size / 12f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
        {
            for (int i = 0; i < 8; i++)
            {
                double a = i * Math.PI / 4;
                float r1 = size * 0.34f, r2 = size * 0.47f;
                g.DrawLine(pen, c + (float)Math.Cos(a) * r1, c + (float)Math.Sin(a) * r1,
                                c + (float)Math.Cos(a) * r2, c + (float)Math.Sin(a) * r2);
            }
        }
        // disc
        float d = size * 0.5f;
        using (var brush = new LinearGradientBrush(new RectangleF(c - d / 2, c - d / 2, d, d), gold, deep, 45f))
            g.FillEllipse(brush, c - d / 2, c - d / 2, d, d);
        return bmp;
    }

    public static Icon CreateIcon(int size)
    {
        using var bmp = DrawSun(size);
        var h = bmp.GetHicon();
        try { return (Icon)Icon.FromHandle(h).Clone(); }
        finally { DestroyIcon(h); }
    }

    public static System.Windows.Media.ImageSource CreateImageSource(int size)
    {
        using var bmp = DrawSun(size);
        using var ms = new System.IO.MemoryStream();
        bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
        ms.Position = 0;
        var img = new System.Windows.Media.Imaging.BitmapImage();
        img.BeginInit();
        img.CacheOption = System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;
        img.StreamSource = ms;
        img.EndInit();
        img.Freeze();
        return img;
    }
}
