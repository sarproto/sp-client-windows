using Microsoft.Win32;
using System.Windows;

namespace TrustTunnel.App.Services;

public static class ThemeManager
{
    public static bool IsSystemDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int value && value == 0;
        }
        catch
        {
            return true;
        }
    }

    public static void Apply(Core.Models.AppTheme theme)
    {
        if (Application.Current == null) return;
        var effective = theme == Core.Models.AppTheme.System
            ? (IsSystemDark() ? Core.Models.AppTheme.Dark : Core.Models.AppTheme.Light)
            : theme;
        var source = new Uri(effective == Core.Models.AppTheme.Light
            ? "Themes/Light.xaml"
            : "Themes/Dark.xaml", UriKind.Relative);
        var dictionary = new ResourceDictionary { Source = source };
        var merged = Application.Current.Resources.MergedDictionaries;
        if (merged.Count == 0) merged.Add(dictionary);
        else merged[0] = dictionary;
    }

    public static void ApplyToHandle(IntPtr handle)
    {
        var theme = AppServices.State?.Settings.Theme ?? Core.Models.AppTheme.Dark;
        var dark = theme == Core.Models.AppTheme.Dark ||
                   (theme == Core.Models.AppTheme.System && IsSystemDark());
        var value = dark ? 1 : 0;
        try { DwmSetWindowAttribute(handle, 20, ref value, sizeof(int)); } catch { /* ignore */ }
        try
        {
            var corner = 2;
            DwmSetWindowAttribute(handle, 33, ref corner, sizeof(int));
        }
        catch { /* ignore */ }
    }

    [System.Runtime.InteropServices.DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
}
