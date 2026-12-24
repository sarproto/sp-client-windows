using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using System.Text;
using Saturn.Core.Crypto;
using Saturn.Core.Models;
using Saturn.Core.Platform;
using Saturn.Core.Toml;
using Saturn.Engine;
using Saturn.Platform.Windows;

namespace Saturn.Tests;

public class EngineSmokeTests
{
    [Theory]
    [InlineData(SaturnTransport.Quic, "quic")]
    [InlineData(SaturnTransport.Tcp, "tcp")]
    public async Task Native_Saturn_Client_And_Server_Relay_Real_Traffic(SaturnTransport transport, string expectedTransport)
    {
        var engineDir = Path.Combine(AppContext.BaseDirectory, "engine");
        var clientExe = Path.Combine(engineDir, "saturn-client.exe");
        var serverExe = Path.Combine(engineDir, "saturn-server.exe");
        Assert.True(File.Exists(clientExe), $"Missing {clientExe}");
        Assert.True(File.Exists(serverExe), $"Missing {serverExe}");

        // Start local TCP echo backend target.
        using var echoListener = new TcpListener(IPAddress.Loopback, 0);
        echoListener.Start();
        var echoPort = ((IPEndPoint)echoListener.LocalEndpoint).Port;
        using var echoCts = new CancellationTokenSource();
        var echoTask = Task.Run(async () =>
        {
            while (!echoCts.IsCancellationRequested)
            {
                try
                {
                    using var c = await echoListener.AcceptTcpClientAsync(echoCts.Token);
                    var s = c.GetStream();
                    var buf = new byte[1024];
                    var n = await s.ReadAsync(buf, echoCts.Token);
                    if (n > 0) await s.WriteAsync(buf.AsMemory(0, n), echoCts.Token);
                }
                catch { break; }
            }
        });

        var dir = Path.Combine(Path.GetTempPath(), "saturn-e2e-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var (devPriv, devPub) = Ed25519.GenerateKeyPair();
        var (srvPriv, _) = Ed25519.GenerateKeyPair();
        var vpnPort = TestUtil.FreeTcpPort();
        var socksPort = TestUtil.FreeTcpPort();
        var certOut = Path.Combine(dir, "server-cert.der");
        var serverKeyFile = Path.Combine(dir, "server.key");
        await File.WriteAllTextAsync(serverKeyFile, srvPriv + "\n");

        var serverToml = $"""
            listen_udp = "127.0.0.1:{vpnPort}"
            listen_tcp = "127.0.0.1:{vpnPort}"
            stealth = true

            [tls]
            server_key_file = "{serverKeyFile.Replace("\\", "\\\\")}"
            cert_out = "{certOut.Replace("\\", "\\\\")}"
            sni = "localhost"

            [egress]
            allow_private = true

            [[devices]]
            name = "win-e2e"
            public_key = "{devPub}"
            enabled = true
            """;
        var serverCfgPath = Path.Combine(dir, "server.toml");
        await File.WriteAllTextAsync(serverCfgPath, serverToml);

        using var serverProc = new Process
        {
            StartInfo = new ProcessStartInfo
            {
                FileName = serverExe,
                Arguments = $"--config \"{serverCfgPath}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            }
        };
        serverProc.Start();

        var paths = new AppPaths(dir, engineDir);
        paths.EnsureRoot();
        var platform = new WindowsEnginePlatform();
        var runner = new EngineRunner(platform);

        try
        {
            // Read pin SHA-256 from server stdout.
            string? pinHex = null;
            for (var i = 0; i < 40 && pinHex == null; i++)
            {
                var line = await serverProc.StandardOutput.ReadLineAsync();
                if (line == null) break;
                if (line.StartsWith("tls cert sha256: ", StringComparison.OrdinalIgnoreCase))
                    pinHex = line["tls cert sha256: ".Length..].Trim();
            }
            Assert.NotNull(pinHex);

            var profile = new Profile
            {
                Name = "WinE2E",
                Endpoint = new EndpointConfig
                {
                    Addresses = [$"127.0.0.1:{vpnPort}"],
                    CustomSni = "localhost",
                    PinSha256 = pinHex!,
                    DevicePrivateKey = devPriv,
                    Transport = transport,
                    Stealth = true,
                    Padding = true,
                },
            };
            var settings = new AppSettings { StealthMode = true, EngineSocksPort = socksPort };
            var config = ClientConfigWriter.Build(profile, settings, ConnectionMode.Proxy, socksPort, includeDeviceKey: false);
            var clientCfgPath = Path.Combine(dir, "client.toml");
            await File.WriteAllTextAsync(clientCfgPath, config.Toml);

            await runner.StartAsync(clientExe, clientCfgPath, engineDir, devPriv);
            await runner.WaitForReadyAsync(TimeSpan.FromSeconds(15));

            // Perform SOCKS5 TCP CONNECT to local echo target through saturn-client -> saturn-server.
            using var cli = new TcpClient();
            await cli.ConnectAsync(IPAddress.Loopback, socksPort);
            var stream = cli.GetStream();
            await stream.WriteAsync(new byte[] { 5, 1, 0 });
            var greet = new byte[2];
            await stream.ReadExactlyAsync(greet);
            Assert.Equal(new byte[] { 5, 0 }, greet);

            var portBytes = BitConverter.GetBytes((ushort)echoPort);
            if (BitConverter.IsLittleEndian) Array.Reverse(portBytes);
            await stream.WriteAsync(new byte[] { 5, 1, 0, 1, 127, 0, 0, 1, portBytes[0], portBytes[1] });
            var rep = new byte[10];
            await stream.ReadExactlyAsync(rep);
            Assert.Equal(0, rep[1]);

            var payload = Encoding.UTF8.GetBytes("saturn-v1-windows-e2e-" + expectedTransport);
            await stream.WriteAsync(payload);
            var reply = new byte[payload.Length];
            await stream.ReadExactlyAsync(reply);
            Assert.Equal(payload, reply);
            Assert.Equal(expectedTransport, runner.ActiveTransport);
        }
        finally
        {
            echoCts.Cancel();
            echoListener.Stop();
            await runner.StopAsync(TimeSpan.FromSeconds(5));
            await runner.DisposeAsync();
            try { if (!serverProc.HasExited) serverProc.Kill(true); } catch { }
            try { Directory.Delete(dir, true); } catch { }
        }
    }
}
