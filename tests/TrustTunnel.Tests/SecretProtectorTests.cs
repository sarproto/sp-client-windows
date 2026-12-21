using System.Text;
using TrustTunnel.Core.Platform;
using TrustTunnel.Platform.Windows;

namespace TrustTunnel.Tests;

public class SecretProtectorTests
{
    [Fact]
    public void Dpapi_Protects_And_Restores_Secrets()
    {
        ISecretProtector protector = new DpapiSecretProtector();
        var encrypted = protector.Protect("p@ssw0rd:with/symbols");
        Assert.StartsWith("dpapi1:", encrypted);
        Assert.DoesNotContain("p@ssw0rd", encrypted);
        Assert.Equal("p@ssw0rd:with/symbols", protector.Unprotect(encrypted));
    }

    [Fact]
    public void Portable_Fallback_Protects_And_Reads_Legacy_Plain_Values()
    {
        var protector = new Base64SecretProtector();
        var encrypted = protector.Protect("p@ssw0rd");
        Assert.StartsWith("plain1:", encrypted);
        Assert.DoesNotContain("p@ssw0rd", encrypted);
        Assert.Equal("p@ssw0rd", protector.Unprotect(encrypted));

        // Windows and portable implementations both accept legacy plain1 values.
        ISecretProtector dpapi = new DpapiSecretProtector();
        var plain = "plain1:" + Convert.ToBase64String(Encoding.UTF8.GetBytes("fallback"));
        Assert.Equal("fallback", dpapi.Unprotect(plain));
        Assert.Equal("fallback", protector.Unprotect(plain));
        Assert.Equal("raw", protector.Unprotect("raw"));
        Assert.Equal("", protector.Unprotect(""));
        Assert.Equal("", protector.Protect(""));
    }
}
