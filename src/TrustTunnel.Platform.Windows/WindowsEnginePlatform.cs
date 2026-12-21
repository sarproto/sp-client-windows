using System.Diagnostics;
using System.Runtime.InteropServices;
using TrustTunnel.Engine;

namespace TrustTunnel.Platform.Windows;

/// <summary>Windows specifics of the official TrustTunnel client process (trusttunnel_client.exe + wintun.dll).</summary>
public sealed class WindowsEnginePlatform : IEnginePlatform
{
    public string ExecutableName => "trusttunnel_client.exe";
    public string DownloadAssetMarker => "windows-x86_64";
    public IReadOnlyList<string> RuntimeFiles { get; } = ["wintun.dll"];

    public bool TrySendInterrupt(Process process)
    {
        try
        {
            // The GUI app has no console, so attaching to the engine's console is safe.
            // When the host itself has a console (dotnet test, dotnet run), detaching would
            // disturb the host: skip the graceful path and let the caller terminate the process.
            if (GetConsoleWindow() != IntPtr.Zero) return false;
            if (!AttachConsole((uint)process.Id)) return false;
            try
            {
                SetConsoleCtrlHandler(IntPtr.Zero, true);
                return GenerateConsoleCtrlEvent(CtrlCEvent, 0);
            }
            finally
            {
                FreeConsole();
                SetConsoleCtrlHandler(IntPtr.Zero, false);
            }
        }
        catch
        {
            return false;
        }
    }

    private const int CtrlCEvent = 0;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool FreeConsole();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GetConsoleWindow();

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool AttachConsole(uint processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GenerateConsoleCtrlEvent(uint controlEvent, uint processGroupId);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetConsoleCtrlHandler(IntPtr handler, bool add);
}
