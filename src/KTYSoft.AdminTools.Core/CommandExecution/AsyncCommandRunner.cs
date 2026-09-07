using System.Diagnostics;
using System.Text;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Core.CommandExecution;

/// <summary>
/// Çıktıyı metin olarak toplayan basit yardımcı. Network araçları (ping, tracert, nslookup)
/// ve benzeri hazır komutlar için kullanılır. Parametreler ArgumentList ile aktarılır
/// (komut enjeksiyonu önlenir).
/// </summary>
public sealed class AsyncCommandRunner
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);

    public async Task<string> RunCaptureAsync(string fileName, IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };
        foreach (var a in args)
        {
            psi.ArgumentList.Add(a);
        }

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        try
        {
            using var proc = new Process { StartInfo = psi };
            proc.OutputDataReceived += (_, e) => { if (e.Data != null) stdout.AppendLine(e.Data); };
            proc.ErrorDataReceived += (_, e) => { if (e.Data != null) stderr.AppendLine(e.Data); };
            if (!proc.Start())
            {
                return "Komut başlatılamadı.";
            }

            proc.BeginOutputReadLine();
            proc.BeginErrorReadLine();

            var waitForExit = proc.WaitForExitAsync();
            var completed = await Task.WhenAny(waitForExit, Task.Delay(DefaultTimeout));
            if (completed != waitForExit)
            {
                return "Zaman aşımı";
            }

            var combined = stdout.ToString();
            if (stderr.Length > 0)
            {
                combined += Environment.NewLine + "[STDERR]" + Environment.NewLine + stderr.ToString();
            }

            return combined.TrimEnd('\r', '\n');
        }
        catch (Exception ex)
        {
            return $"Hata: {ex.Message}";
        }
    }

    public async Task<string> RunCmdAsync(string command)
    {
        return await RunCaptureAsync("cmd.exe", new[] { "/c", command });
    }

    public async Task<string> RunPowerShellAsync(string command)
    {
        return await RunCaptureAsync("powershell.exe", new[] { "-NoProfile", "-NonInteractive", "-Command", command });
    }
}