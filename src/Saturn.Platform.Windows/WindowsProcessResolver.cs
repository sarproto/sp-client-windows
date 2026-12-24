using System.Collections.Concurrent;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using Saturn.Core.Platform;

namespace Saturn.Platform.Windows;

/// <summary>Resolves the process that owns a loopback TCP connection via the Windows TCP owner-PID table.</summary>
public sealed class WindowsProcessResolver : IProcessResolver
{
    private static readonly TimeSpan EndpointTtl = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan PidTtl = TimeSpan.FromSeconds(5);

    private readonly ConcurrentDictionary<int, (string Name, DateTimeOffset Expires)> _pidCache = new();
    private readonly ConcurrentDictionary<string, (string Name, DateTimeOffset Expires)> _endpointCache = new();

    public string? GetProcessName(IPEndPoint client, int listenerPort)
    {
        var now = DateTimeOffset.UtcNow;
        var key = client + "/" + listenerPort;
        if (_endpointCache.TryGetValue(key, out var cached) && cached.Expires > now)
            return cached.Name;

        var pid = FindOwnerPid(client.Port, listenerPort);
        if (pid <= 0) return null;

        string name;
        if (_pidCache.TryGetValue(pid, out var pidEntry) && pidEntry.Expires > now)
        {
            name = pidEntry.Name;
        }
        else
        {
            try
            {
                using var proc = Process.GetProcessById(pid);
                name = proc.ProcessName;
            }
            catch
            {
                name = "";
            }
            if (_pidCache.Count > 1000) _pidCache.Clear();
            _pidCache[pid] = (name, now + PidTtl);
        }

        if (string.IsNullOrEmpty(name)) return null;
        if (_endpointCache.Count > 2000) _endpointCache.Clear();
        _endpointCache[key] = (name, now + EndpointTtl);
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

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var buffer = Marshal.AllocHGlobal(size);
            try
            {
                result = GetExtendedTcpTable(buffer, ref size, false, (int)family, TcpTableOwnerPidAll, 0);
                if (result == ErrorInsufficientBuffer) continue;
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
                        // MIB_TCPROW_OWNER_PID: dwState(0), dwLocalAddr(4), dwLocalPort(8), dwRemoteAddr(12), dwRemotePort(16), dwOwningPid(20)
                        localPort = ReadPort(ptr, 8);
                        remotePort = ReadPort(ptr, 16);
                        pid = Marshal.ReadInt32(ptr, 20);
                    }
                    else
                    {
                        // MIB_TCP6ROW_OWNER_PID: LocalAddr(0..15), LocalScopeId(16), LocalPort(20), RemoteAddr(24..39), RemoteScopeId(40), RemotePort(44), State(48), OwningPid(52)
                        localPort = ReadPort(ptr, 20);
                        remotePort = ReadPort(ptr, 44);
                        pid = Marshal.ReadInt32(ptr, 52);
                    }
                    if (localPort == clientPort && remotePort == listenerPort) return pid;
                }
                return 0;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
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
