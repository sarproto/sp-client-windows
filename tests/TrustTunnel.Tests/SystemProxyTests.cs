using Microsoft.Win32;
using TrustTunnel.Platform.Windows;

namespace TrustTunnel.Tests;

public class SystemProxyTests
{
    [Fact]
    public void Enable_Writes_Mixed_Http_And_Socks_Proxy_And_Restore_Returns_Previous_State()
    {
        var proxy = new WindowsSystemProxy();
        var snapshot = proxy.Capture();
        try
        {
            proxy.Enable("127.0.0.1:19999");
            Assert.True(proxy.IsOurProxyActive("127.0.0.1:19999"));
            Assert.False(proxy.IsOurProxyActive("127.0.0.1:19998"));
            using var key = Registry.CurrentUser.OpenSubKey(
                @"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
            var server = key?.GetValue("ProxyServer") as string;
            Assert.Contains("http=127.0.0.1:19999", server);
            Assert.Contains("https=127.0.0.1:19999", server);
            Assert.Contains("socks=127.0.0.1:19999", server);
            Assert.Equal(1, key?.GetValue("ProxyEnable") as int?);
        }
        finally
        {
            proxy.Restore(snapshot);
        }

        using var restored = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Internet Settings");
        Assert.Equal(snapshot.ProxyServer, restored?.GetValue("ProxyServer") as string ?? "");
        Assert.Equal(snapshot.ProxyEnable, restored?.GetValue("ProxyEnable") as int? ?? 0);
    }
}
