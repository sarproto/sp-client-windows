using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using TrustTunnel.Core.Platform;

namespace TrustTunnel.Platform.Windows;

/// <summary>Resolves the process that owns a loopback TCP connection via the Windows TCP owner-PID table.</summary>
public sealed class WindowsProcessResolver : IProcessResolver
{
    private readonly ConcurrentDictionary<int, string> _cache = new();
    private readonly ConcurrentDictionary<string, string> _endpointCache = new();

    public string? GetProcessName(IPEndPoint client, int listenerPort)
    {
        var key = client + "/" + listenerPort;
        if (_endpointCache.TryGetValue(key, out var cached)) return cached;
        var pid = FindOwnerPid(client.Port, listenerPort);
        if (pid <= 0) return null;
        if (!_cache.TryGetValue(pid, out var name))
        {
            try
            {
                name = Process.GetProcessById(pid).ProcessName;
                _cache[pid] = name;
            }
            catch
            {
                name = "";
            }
        }
        if (string.IsNullOrEmpty(name)) return null;
        if (_endpointCache.Count > 2000) _endpointCache.Clear();
        _endpointCache[key] = name;
        return name;
    }

    private static int FindOwnerPid(int clientPort, int listenerPort)
    {
        var pid = FindInTable(AddressFamily.InterNetwork, clientPort, listenerPort);
        if (pid > 0) return pid;
        return FindInTable(AddressFamily.InterNetworkV6, clientPort, listenerPort);
    }

    private static int FindInTable(AddressFamily family, int clientPort, int listenerPort)
    {
        var size = 0;
        var result = GetExtendedTcpTable(IntPtr.Zero, ref size, false, (int)family, TcpTableOwnerPidAll, 0);
        if (result != ErrorInsufficientBuffer) return 0;
        var buffer = Marshal.AllocHGlobal(size);
        try
        {
            result = GetExtendedTcpTable(buffer, ref size, false, (int)family, TcpTableOwnerPidAll, 0);
            if (result != 0) return 0;
            var count = Marshal.ReadInt32(buffer);
            var rowSize = family == AddressFamily.InterNetwork ? 24 : 56;
            var rowPtr = IntPtr.Add(buffer, 4);
            for (var i = 0; i < count; i++)
            {
                var ptr = IntPtr.Add(rowPtr, i * rowSize);
                int localPort, remotePort, pid;
                if (family == AddressFamily.InterNetwork)
                {
                    localPort = ReadPort(ptr, 8);
                    remotePort = ReadPort(ptr, 16);
                    pid = Marshal.ReadInt32(ptr, 20);
                }
                else
                {
                    localPort = ReadPort(ptr, 20);
                    remotePort = ReadPort(ptr, 40);
                    pid = Marshal.ReadInt32(ptr, 52);
                }
                if (localPort == clientPort && remotePort == listenerPort) return pid;
            }
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
        return 0;
    }

    private static int ReadPort(IntPtr row, int offset)
    {
        var raw = Marshal.ReadInt32(row, offset);
        return (raw & 0xFF) << 8 | (raw >> 8 & 0xFF);
    }

    private const int TcpTableOwnerPidAll = 5;
    private const int ErrorInsufficientBuffer = 122;

    [DllImport("iphlpapi.dll", SetLastError = true)]
    private static extern int GetExtendedTcpTable(IntPtr table, ref int size, bool sort, int ipVersion,
        int tableClass, int reserved);
}
