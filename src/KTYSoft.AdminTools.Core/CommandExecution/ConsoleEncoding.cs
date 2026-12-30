using System.Runtime.InteropServices;
using System.Text;

namespace KTYSoft.AdminTools.Core.CommandExecution;

/// <summary>
/// Konsol araçlarının çıktısını doğru kod sayfasıyla okumak için kodlama seçimi.
/// cmd ve klasik araçlar OEM kod sayfasıyla (Türkçe Windows'ta 857) yazar, UTF-8 ile değil.
/// </summary>
internal static class ConsoleEncoding
{
    /// <summary>PowerShell'e çıktısını UTF-8 yazdırır; OEM'de olmayan karakterler de korunur.</summary>
    public const string PowerShellUtf8Prefix = "[Console]::OutputEncoding=[System.Text.Encoding]::UTF8; ";

    public static Encoding Oem { get; } = GetOem();

    /// <summary>sfc.exe, yönlendirilen çıktıya UTF-16 yazan tek araçtır.</summary>
    public static Encoding ForCmd(string command) =>
        command.TrimStart().StartsWith("sfc", StringComparison.OrdinalIgnoreCase)
            ? new UnicodeEncoding(bigEndian: false, byteOrderMark: false)
            : Oem;

    private static Encoding GetOem()
    {
        try
        {
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
            return Encoding.GetEncoding((int)GetOEMCP());
        }
        catch
        {
            return Encoding.UTF8;
        }
    }

    [DllImport("kernel32.dll")]
    private static extern uint GetOEMCP();
}
