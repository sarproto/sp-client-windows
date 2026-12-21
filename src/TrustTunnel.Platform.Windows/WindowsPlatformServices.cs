using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Security.Principal;
using Microsoft.Win32;
using TrustTunnel.Core.Platform;

namespace TrustTunnel.Platform.Windows;

public sealed class WindowsPrivilegeService : IPrivilegeService
{
    public bool IsElevationSupported => true;

    public bool IsElevated
    {
        get
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                var principal = new WindowsPrincipal(identity);
                return principal.IsInRole(WindowsBuiltInRole.Administrator);
            }
            catch
            {
                return false;
            }
        }
    }

    public string ExecutablePath
    {
        get
        {
            var path = Environment.ProcessPath;
            if (!string.IsNullOrWhiteSpace(path) && File.Exists(path)) return path;
            return Path.Combine(AppContext.BaseDirectory, "TrustTunnelUI.exe");
        }
    }

    public bool RelaunchElevated(string arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = ExecutablePath,
                Arguments = arguments,
                UseShellExecute = true,
                Verb = "runas",
                WorkingDirectory = AppContext.BaseDirectory,
            };
            Process.Start(startInfo);
            return true;
        }
        catch (System.ComponentModel.Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return false;
        }
        catch
        {
            return false;
        }
    }
}

public sealed class WindowsStartupService(IPrivilegeService privileges) : IStartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "TrustTunnelUI";

    public bool IsSupported => true;

    public bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, false);
        return key?.GetValue(ValueName) is string value && value.Length > 0;
    }

    public void SetEnabled(bool enabled)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey, true);
        if (key == null) return;
        if (enabled)
            key.SetValue(ValueName, $"\"{privileges.ExecutablePath}\" --autostart --minimized", RegistryValueKind.String);
        else
            key.DeleteValue(ValueName, false);
    }
}

public sealed class WindowsProtocolService(IPrivilegeService privileges) : IUrlProtocolService
{
    private const string Scheme = "tt";

    public bool IsSupported => true;

    public bool IsRegistered()
    {
        using var key = Registry.CurrentUser.OpenSubKey($@"Software\Classes\{Scheme}\shell\open\command", false);
        return key?.GetValue(null) is string value &&
               value.Contains(privileges.ExecutablePath, StringComparison.OrdinalIgnoreCase);
    }

    public void Register()
    {
        using var root = Registry.CurrentUser.CreateSubKey($@"Software\Classes\{Scheme}", true);
        if (root == null) return;
        root.SetValue(null, "URL:TrustTunnel deep link");
        root.SetValue("URL Protocol", "");
        using var icon = root.CreateSubKey("DefaultIcon");
        icon?.SetValue(null, $"\"{privileges.ExecutablePath}\",0");
        using var command = root.CreateSubKey(@"shell\open\command");
        command?.SetValue(null, $"\"{privileges.ExecutablePath}\" --import \"%1\"");
    }

    public void Unregister()
    {
        try { Registry.CurrentUser.DeleteSubKeyTree($@"Software\Classes\{Scheme}", false); } catch { /* ignore */ }
    }
}

public sealed class WindowsTrafficMeter : ITrafficMeter
{
    public AdapterCounters Read(string adapterName)
    {
        if (string.IsNullOrWhiteSpace(adapterName)) return default;
        try
        {
            foreach (var nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (!nic.Name.Contains(adapterName, StringComparison.OrdinalIgnoreCase) &&
                    !(nic.Description ?? "").Contains(adapterName, StringComparison.OrdinalIgnoreCase) &&
                    !(nic.Id ?? "").Contains(adapterName, StringComparison.OrdinalIgnoreCase))
                    continue;
                var stats = nic.GetIPStatistics();
                return new AdapterCounters(stats.BytesReceived, stats.BytesSent);
            }
        }
        catch
        {
            // ignore
        }
        return default;
    }
}
