using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using TrustTunnel.Core.Models;
using TrustTunnel.Core.Platform;
using TrustTunnel.Core.Toml;
using TrustTunnel.Engine;
using TrustTunnel.Platform.Windows;

namespace TrustTunnel.Tests;

public class EngineSmokeTests
{
    [Fact]
    public async Task Official_Engine_Starts_Socks_Listener_And_Stops()
    {
        var paths = new AppPaths(
            Path.Combine(Path.GetTempPath(), "ttui-engine-smoke-" + Guid.NewGuid().ToString("N")),
            Path.Combine(AppContext.BaseDirectory, "engine"));
        paths.EnsureRoot();
        var platform = new WindowsEnginePlatform();
        var engine = new EngineLocator(paths, platform).Find();
        Assert.NotNull(engine);
        Assert.True(File.Exists(engine!.ExecutablePath));

        var port = TestUtil.FreeTcpPort();
        var profile = new Profile
        {
            Name = "Smoke",
            Endpoint = new EndpointConfig
            {
                Hostname = "localhost",
                Addresses = ["127.0.0.1:9"],
                Username = "test",
                Password = "test",
                SkipVerification = true,
                HasIpv6 = false,
                UpstreamProtocol = UpstreamProtocol.Http2,
            },
        };
        var settings = new AppSettings { LogLevel = "info", KillSwitch = false };
        var config = ClientConfigWriter.Build(profile, settings, ConnectionMode.Proxy, port);
        var dir = Path.Combine(Path.GetTempPath(), "ttui-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);
        var configPath = Path.Combine(dir, "client.toml");
        await File.WriteAllTextAsync(configPath, config.Toml);

        var runner = new EngineRunner(platform);
        try
        {
            await runner.StartAsync(engine.ExecutablePath, configPath, engine.WorkingDirectory);
            await runner.WaitForReadyAsync(TimeSpan.FromSeconds(30));

            using var client = new TcpClient();
            await client.ConnectAsync(IPAddress.Loopback, port);
            Assert.True(client.Connected);
        }
        finally
        {
            await runner.StopAsync(TimeSpan.FromSeconds(6));
            await runner.DisposeAsync();
            try { Directory.Delete(dir, true); } catch { /* ignore */ }
            try { Directory.Delete(paths.Root, true); } catch { /* ignore */ }
        }
    }
}
