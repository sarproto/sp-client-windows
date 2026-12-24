using System.Diagnostics;
using Saturn.Engine;

namespace Saturn.Platform.Windows;

/// <summary>Windows specifics of the native SATURN v1.0 client process (saturn-client.exe + wintun.dll).</summary>
public sealed class WindowsEnginePlatform : IEnginePlatform
{
    public string ExecutableName => "saturn-client.exe";
    public string DownloadAssetMarker => "windows-x86_64";
    public IReadOnlyList<string> RuntimeFiles { get; } = ["wintun.dll"];

    public bool TrySendInterrupt(Process process)
    {
        // Graceful shutdown is driven by stdin {"cmd":"stop"} in EngineRunner.
        return false;
    }
}
