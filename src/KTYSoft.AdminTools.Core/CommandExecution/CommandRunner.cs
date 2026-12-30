using System.Diagnostics;
using System.Text;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Core.CommandExecution;

/// <summary>Çalışan komutun canlı çıktı satırı.</summary>
public readonly record struct OutputLine(string Text, bool IsError);

/// <summary>
/// Komutları güvenli şekilde çalıştıran yürütücü (TASK-013).
/// stdout/stderr yakalama, exit code, timeout, cancellation ve encoding yönetimi sağlar.
/// Kullanıcı girdisi doğrudan shell komutu olarak çalıştırılmaz; parametreler güvenli şekilde aktarılır.
/// </summary>
public sealed class CommandRunner
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);
    private static readonly TimeSpan KillWait = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Kabuk komutunu çalıştırır.
    /// </summary>
    /// <param name="timeout">Varsayılan 120 sn. Uzun süren işlemler (sfc, DISM) için artırılmalıdır.</param>
    /// <param name="progress">Verilirse stdout/stderr satırları geldikçe bildirilir (canlı çıktı).</param>
    /// <remarks>
    /// Yönetici gerektiren komutlar için <c>runas</c> kullanılmaz: yükseltilmiş bir işlemin
    /// stdout/stderr'i üst işlem tarafından yakalanamaz. Uygulama yükseltilmemişse
    /// <see cref="CommandResult.RequiresElevation"/> ile döner; çağıran taraf kullanıcıya
    /// "Yönetici olarak yeniden başlat" seçeneği sunar (TASK-014).
    /// </remarks>
    public Task<CommandResult> RunAsync(
        string command,
        CommandShell shell,
        bool requiresAdmin,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null,
        IProgress<OutputLine>? progress = null)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            throw new ArgumentException("Komut boş olamaz.", nameof(command));
        }

        if (requiresAdmin && !SystemInformation.SystemInfoService.IsAdministrator())
        {
            return Task.FromResult(new CommandResult
            {
                ExitCode = -1,
                RequiresElevation = true,
                ErrorMessage = "Bu işlem yönetici yetkisi gerektirir."
            });
        }

        var startInfo = new ProcessStartInfo();
        Encoding encoding;
        if (shell == CommandShell.Cmd)
        {
            startInfo.FileName = "cmd.exe";
            // cmd kendi tırnak kurallarını kullanır; ArgumentList içteki tırnakları \" yaparak komutu bozar.
            startInfo.Arguments = $"/d /s /c \"{command}\"";
            encoding = ConsoleEncoding.ForCmd(command);
        }
        else
        {
            startInfo.FileName = "powershell.exe";
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-NonInteractive");
            startInfo.ArgumentList.Add("-Command");
            startInfo.ArgumentList.Add(ConsoleEncoding.PowerShellUtf8Prefix + command);
            encoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
        }

        return RunProcessAsync(startInfo, encoding, cancellationToken, timeout ?? DefaultTimeout, progress);
    }

    /// <summary>
    /// Bir programı kabuk olmadan çalıştırır. Argümanlar ayrı listeyle aktarılır (TASK-020).
    /// </summary>
    public Task<CommandResult> RunExecutableAsync(
        string fileName,
        IReadOnlyList<string> arguments,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null,
        IProgress<OutputLine>? progress = null)
    {
        var startInfo = new ProcessStartInfo { FileName = fileName };
        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        return RunProcessAsync(startInfo, ConsoleEncoding.Oem, cancellationToken, timeout ?? DefaultTimeout, progress);
    }

    private static async Task<CommandResult> RunProcessAsync(
        ProcessStartInfo startInfo,
        Encoding encoding,
        CancellationToken cancellationToken,
        TimeSpan timeout,
        IProgress<OutputLine>? progress)
    {
        startInfo.RedirectStandardInput = true;
        startInfo.RedirectStandardOutput = true;
        startInfo.RedirectStandardError = true;
        startInfo.UseShellExecute = false;
        startInfo.CreateNoWindow = true;
        startInfo.StandardOutputEncoding = encoding;
        startInfo.StandardErrorEncoding = encoding;

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        var sw = Stopwatch.StartNew();

        CommandResult Result(int exitCode, string? error = null, bool timedOut = false, bool cancelled = false) => new()
        {
            ExitCode = exitCode,
            StdOut = Snapshot(stdout),
            StdErr = Snapshot(stderr),
            Duration = sw.Elapsed,
            ErrorMessage = error,
            TimedOut = timedOut,
            Cancelled = cancelled
        };

        try
        {
            using var process = new Process { StartInfo = startInfo };
            process.OutputDataReceived += (_, e) => Append(stdout, e.Data, isError: false);
            process.ErrorDataReceived += (_, e) => Append(stderr, e.Data, isError: true);

            process.Start();
            // Girdi bekleyen araçlar (nslookup, chkdsk soruları) takılmasın diye girdi hemen kapatılır.
            process.StandardInput.Close();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            stop.CancelAfter(timeout);
            try
            {
                await process.WaitForExitAsync(stop.Token).ConfigureAwait(false);
                return Result(process.ExitCode);
            }
            catch (OperationCanceledException)
            {
                await KillAsync(process).ConfigureAwait(false);
                return cancellationToken.IsCancellationRequested
                    ? Result(-1, "Komut kullanıcı tarafından iptal edildi.", cancelled: true)
                    : Result(-1, $"Komut zaman aşımına uğradı ({timeout.TotalSeconds:0} sn).", timedOut: true);
            }
        }
        catch (Exception ex)
        {
            return Result(-1, ex.Message);
        }

        void Append(StringBuilder buffer, string? line, bool isError)
        {
            if (line == null)
            {
                return;
            }

            lock (buffer)
            {
                buffer.AppendLine(line);
            }

            progress?.Report(new OutputLine(line, isError));
        }
    }

    private static async Task KillAsync(Process process)
    {
        try
        {
            process.Kill(entireProcessTree: true);
            using var wait = new CancellationTokenSource(KillWait);
            await process.WaitForExitAsync(wait.Token).ConfigureAwait(false);
        }
        catch
        {
            // İşlem zaten kapanmış olabilir.
        }
    }

    /// <summary>Async okuyucu hâlâ yazıyor olabilir; tutarlı bir kopya için kilit altında okur.</summary>
    private static string Snapshot(StringBuilder buffer)
    {
        lock (buffer)
        {
            return buffer.ToString().TrimEnd();
        }
    }
}
