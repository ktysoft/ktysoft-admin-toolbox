using System.ComponentModel;
using System.Diagnostics;

namespace KTYSoft.AdminTools.Core.WindowsTools;

/// <summary>
/// Sık kullanılan Windows yönetim araçlarını başlatır (TASK-003).
/// Araç bulunamazsa uygulama çökmez; anlaşılır hata döner.
/// </summary>
public sealed class WindowsToolsService
{
    private const string MscExtension = ".msc";
    private const string ExeExtension = ".exe";
    private const int ErrorCancelledByUser = 1223; // ERROR_CANCELLED (UAC iptali)

    private static readonly string WindowsDir =
        Environment.GetFolderPath(Environment.SpecialFolder.Windows);

    private static readonly string System32Dir =
        Environment.GetFolderPath(Environment.SpecialFolder.System);

    private static readonly string MmcPath = Path.Combine(System32Dir, "mmc.exe");

    // Açılması için ayrıcalık yükseltme gerektiren araçlar.
    private static readonly HashSet<string> RequiresElevation = new(StringComparer.OrdinalIgnoreCase)
    {
        "secpol.msc", "gpedit.msc", "msconfig", "wf.msc"
    };

    public static readonly string[] Tools =
    {
        "compmgmt.msc", "devmgmt.msc", "diskmgmt.msc", "eventvwr.msc",
        "services.msc", "taskschd.msc", "regedit.exe", "secpol.msc",
        "gpedit.msc", "msconfig", "msinfo32", "resmon", "perfmon", "wf.msc"
    };

    /// <summary>
    /// Whitelist'teki araç adını gerçek dosya yoluna çözer.
    /// Bulunamazsa null döner (örn. Home sürümünde gpedit.msc yok).
    /// </summary>
    public static string? ResolvePath(string tool)
    {
        if (string.IsNullOrWhiteSpace(tool) || !Tools.Contains(tool, StringComparer.OrdinalIgnoreCase))
        {
            return null;
        }

        var fileName = Path.HasExtension(tool) ? tool : tool + ExeExtension;

        // Çoğu araç System32 altında; regedit.exe gibi bazıları doğrudan Windows dizininde.
        foreach (var dir in new[] { System32Dir, WindowsDir })
        {
            var candidate = Path.Combine(dir, fileName);
            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return null;
    }

    /// <summary>
    /// Araç komutunu başlatır. Başarı/başarısızlık bilgisi ve hata mesajı döner.
    /// Kullanıcı UAC istemini iptal ederse bu bir hata olarak raporlanmaz.
    /// </summary>
    public static (bool Success, string? Error) Launch(string tool)
    {
        var fullPath = ResolvePath(tool);
        if (fullPath is null)
        {
            return (false, $"Araç bu Windows sürümünde bulunamadı: {tool}");
        }

        try
        {
            var startInfo = new ProcessStartInfo
            {
                UseShellExecute = true,
                WorkingDirectory = System32Dir
            };

            if (fullPath.EndsWith(MscExtension, StringComparison.OrdinalIgnoreCase))
            {
                // .msc dosyaları MMC ile açılır; dosya ilişkilendirmesine bağlı kalınmaz.
                startInfo.FileName = MmcPath;
                startInfo.Arguments = $"\"{fullPath}\"";
            }
            else
            {
                startInfo.FileName = fullPath;
            }

            if (RequiresElevation.Contains(tool))
            {
                startInfo.Verb = "runas";
            }

            using var proc = Process.Start(startInfo);
            return proc == null
                ? (false, "Araç başlatılamadı.")
                : (true, null);
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == ErrorCancelledByUser)
        {
            // Kullanıcı UAC istemini iptal etti; sessizce başarılı say.
            return (true, null);
        }
        catch (Exception ex)
        {
            return (false, ex.Message);
        }
    }
}
