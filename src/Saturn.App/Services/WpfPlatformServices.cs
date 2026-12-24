using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Saturn.Core.Models;
using Saturn.Core.Platform;
using Saturn.Presentation.Services;

namespace Saturn.App.Services;

/// <summary>Marshals callbacks onto the WPF dispatcher thread.</summary>
public sealed class WpfUiDispatcher : IUiDispatcher
{
    private static Dispatcher? Dispatcher => Application.Current?.Dispatcher;

    public bool IsOnUiThread => Dispatcher?.CheckAccess() ?? true;

    public void Post(Action action)
    {
        var dispatcher = Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess()) action();
        else dispatcher.BeginInvoke(action);
    }

    public Task InvokeAsync(Action action)
    {
        var dispatcher = Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            action();
            return Task.CompletedTask;
        }
        return dispatcher.InvokeAsync(action).Task;
    }
}

/// <summary>WPF clipboard adapter. Clipboard access can fail when another app holds the clipboard, so errors are swallowed.</summary>
public sealed class WpfClipboardService : IClipboardService
{
    public Task<string?> GetTextAsync()
    {
        try
        {
            return Task.FromResult<string?>(Clipboard.ContainsText() ? Clipboard.GetText() : null);
        }
        catch
        {
            return Task.FromResult<string?>(null);
        }
    }

    public Task SetTextAsync(string text)
    {
        try { Clipboard.SetText(text); } catch { /* ignore */ }
        return Task.CompletedTask;
    }
}

public sealed class WpfShellLauncher : IShellLauncher
{
    public void OpenFolder(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            Process.Start(new ProcessStartInfo { FileName = path, UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Core.Utils.AppLog.Warn("ui", "Failed to open the folder: " + ex.Message);
        }
    }

    public void OpenUrl(string url)
    {
        try { Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true }); } catch { /* ignore */ }
    }
}

public sealed class WpfThemeService : IThemeService
{
    public void Apply(AppTheme theme) => ThemeManager.Apply(theme);
}

public sealed class WpfAppLifecycle : IAppLifecycle
{
    public string Version
    {
        get
        {
            var v = System.Reflection.Assembly.GetEntryAssembly()?.GetName().Version;
            return v != null ? $"{v.Major}.{v.Minor}.{Math.Max(0, v.Build)}" : "2.0.0";
        }
    }
    public string PlatformName => "Windows";
    public void Shutdown() => Application.Current?.Shutdown();
}
