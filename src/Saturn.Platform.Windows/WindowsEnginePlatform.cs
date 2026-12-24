using System.Diagnostics;
using System.Runtime.InteropServices;
using Saturn.Engine;

namespace Saturn.Platform.Windows;

/// <summary>Windows specifics of the official Saturn client process (saturn_client.exe + wintun.dll).</summary>
public sealed class WindowsEnginePlatform : IEnginePlatform
{
    public string ExecutableName => "saturn_client.exe";
    public string DownloadAssetMarker => "windows-x86_64";
    public IReadOnlyList<string> RuntimeFiles { get; } = ["wintun.dll"];

    public bool TrySendInterrupt(Process process)
    {
        try
        {
            // Never attach/free console when the host process owns one, and keep a conservative
            // no-interrupt fallback because async Ctrl+C delivery races with restoring the handler.
            if (GetConsoleWindow() != IntPtr.Zero) return false;
            return false;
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
