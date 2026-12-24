using System.Runtime.InteropServices;
using System.Text;
using Saturn.Core.Platform;

namespace Saturn.Platform.Windows;

/// <summary>Windows DPAPI adapter for secrets stored on disk (current user scope).</summary>
public sealed class DpapiSecretProtector : ISecretProtector
{
    private const string Prefix = "dpapi1:";
    private const int CryptProtectUiForbidden = 0x1;

    public string Protect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        try
        {
            var data = Encoding.UTF8.GetBytes(value);
            var input = new DataBlob();
            var output = new DataBlob();
            input.Data = Marshal.AllocHGlobal(data.Length);
            input.Size = data.Length;
            Marshal.Copy(data, 0, input.Data, data.Length);
            try
            {
                if (!CryptProtectData(ref input, "Saturn", IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref output))
                    throw new InvalidOperationException("CryptProtectData failed: " + Marshal.GetLastWin32Error());
                var encrypted = new byte[output.Size];
                Marshal.Copy(output.Data, encrypted, 0, output.Size);
                return Prefix + Convert.ToBase64String(encrypted);
            }
            finally
            {
                if (input.Data != IntPtr.Zero) Marshal.FreeHGlobal(input.Data);
                if (output.Data != IntPtr.Zero) LocalFree(output.Data);
            }
        }
        catch (Exception ex)
        {
            Saturn.Core.Utils.AppLog.Warn("security", "DPAPI Protect failed, falling back to Base64: " + ex.Message);
            return new Base64SecretProtector().Protect(value);
        }
    }

    public string Unprotect(string? value)
    {
        if (string.IsNullOrEmpty(value)) return "";
        try
        {
            if (value.StartsWith(Base64SecretProtector.Prefix, StringComparison.Ordinal))
                return Encoding.UTF8.GetString(Convert.FromBase64String(value[Base64SecretProtector.Prefix.Length..]));
            if (!value.StartsWith(Prefix, StringComparison.Ordinal)) return value;

            var encrypted = Convert.FromBase64String(value[Prefix.Length..]);
            var input = new DataBlob { Data = Marshal.AllocHGlobal(encrypted.Length), Size = encrypted.Length };
            Marshal.Copy(encrypted, 0, input.Data, encrypted.Length);
            var output = new DataBlob();
            try
            {
                if (!CryptUnprotectData(ref input, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, CryptProtectUiForbidden, ref output))
                    return "";
                var data = new byte[output.Size];
                Marshal.Copy(output.Data, data, 0, output.Size);
                return Encoding.UTF8.GetString(data);
            }
            finally
            {
                if (input.Data != IntPtr.Zero) Marshal.FreeHGlobal(input.Data);
                if (output.Data != IntPtr.Zero) LocalFree(output.Data);
            }
        }
        catch
        {
            return "";
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DataBlob
    {
        public int Size;
        public IntPtr Data;
    }

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptProtectData(ref DataBlob dataIn, string description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);

    [DllImport("crypt32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern bool CryptUnprotectData(ref DataBlob dataIn, IntPtr description, IntPtr entropy,
        IntPtr reserved, IntPtr prompt, int flags, ref DataBlob dataOut);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr handle);
}
