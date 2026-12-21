using System.Runtime.InteropServices;
using Microsoft.Win32;
using TrustTunnel.Core.Platform;

namespace TrustTunnel.Platform.Windows;

/// <summary>Per-user WinINet proxy management with snapshot/restore.</summary>
public sealed class WindowsSystemProxy : ISystemProxy
{
    private const string KeyPath = @"Software\Microsoft\Windows\CurrentVersion\Internet Settings";
    private const int InternetOptionRefresh = 37;
    private const int InternetOptionSettingsChanged = 39;

    public const string DefaultBypass =
        "<local>;localhost;127.*;10.*;172.16.*;172.17.*;172.18.*;172.19.*;172.20.*;172.21.*;172.22.*;172.23.*;172.24.*;172.25.*;172.26.*;172.27.*;172.28.*;172.29.*;172.30.*;172.31.*;192.168.*;169.254.*;*.local";

    public bool IsSupported => true;

    public SystemProxySnapshot Capture()
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: false);
        if (key == null) return new SystemProxySnapshot { Existed = false };
        return new SystemProxySnapshot
        {
            Existed = true,
            ProxyEnable = key.GetValue("ProxyEnable") is int i ? i : 0,
            ProxyServer = key.GetValue("ProxyServer") as string ?? "",
            ProxyOverride = key.GetValue("ProxyOverride") as string ?? "",
            AutoConfigUrl = key.GetValue("AutoConfigURL") as string ?? "",
        };
    }

    public void Enable(string hostPort, string? bypass = null)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true)
                        ?? throw new InvalidOperationException("Не удалось открыть параметры прокси");
        key.SetValue("ProxyEnable", 1, RegistryValueKind.DWord);
        key.SetValue("ProxyServer", $"http={hostPort};https={hostPort};socks={hostPort}", RegistryValueKind.String);
        key.SetValue("ProxyOverride", bypass ?? DefaultBypass, RegistryValueKind.String);
        key.DeleteValue("AutoConfigURL", throwOnMissingValue: false);
        Refresh();
    }

    public void Disable()
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true);
        key?.SetValue("ProxyEnable", 0, RegistryValueKind.DWord);
        Refresh();
    }

    public void Restore(SystemProxySnapshot snapshot)
    {
        using var key = Registry.CurrentUser.CreateSubKey(KeyPath, writable: true);
        if (key == null) return;
        key.SetValue("ProxyEnable", snapshot.ProxyEnable, RegistryValueKind.DWord);
        if (string.IsNullOrEmpty(snapshot.ProxyServer)) key.DeleteValue("ProxyServer", false);
        else key.SetValue("ProxyServer", snapshot.ProxyServer, RegistryValueKind.String);
        if (string.IsNullOrEmpty(snapshot.ProxyOverride)) key.DeleteValue("ProxyOverride", false);
        else key.SetValue("ProxyOverride", snapshot.ProxyOverride, RegistryValueKind.String);
        if (string.IsNullOrEmpty(snapshot.AutoConfigUrl)) key.DeleteValue("AutoConfigURL", false);
        else key.SetValue("AutoConfigURL", snapshot.AutoConfigUrl, RegistryValueKind.String);
        Refresh();
    }

    public bool IsOurProxyActive(string hostPort)
    {
        using var key = Registry.CurrentUser.OpenSubKey(KeyPath, writable: false);
        if (key == null) return false;
        var enabled = key.GetValue("ProxyEnable") is int i && i != 0;
        var server = key.GetValue("ProxyServer") as string ?? "";
        return enabled && server.Contains(hostPort, StringComparison.OrdinalIgnoreCase);
    }

    public static void Refresh()
    {
        InternetSetOption(IntPtr.Zero, InternetOptionSettingsChanged, IntPtr.Zero, 0);
        InternetSetOption(IntPtr.Zero, InternetOptionRefresh, IntPtr.Zero, 0);
    }

    [DllImport("wininet.dll", SetLastError = true)]
    private static extern bool InternetSetOption(IntPtr hInternet, int dwOption, IntPtr lpBuffer, int dwBufferLength);
}
