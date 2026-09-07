using System.Diagnostics;
using System.Text;
using KTYSoft.AdminTools.Core.Models;

namespace KTYSoft.AdminTools.Core.CommandExecution;

/// <summary>
/// Komutları güvenli şekilde çalıştıran yürütücü (TASK-013).
/// stdout/stderr yakalama, exit code, timeout, cancellation ve encoding yönetimi sağlar.
/// Kullanıcı girdisi doğrudan shell komutu olarak çalıştırılmaz; parametreler güvenli şekilde aktarılır.
/// </summary>
public sealed class CommandRunner
{
    private static readonly TimeSpan DefaultTimeout = TimeSpan.FromSeconds(120);

    public CommandRunner()
    {
    }

    /// <summary>
    /// Merkezi komut tanımını çalıştırır.
    /// </summary>
    /// <param name="progress">Verilirse stdout/stderr satırları geldikçe bildirilir (canlı çıktı).</param>
    /// <param name="timeout">Varsayılan 120 sn. Uzun süren işlemler (sfc, DISM) için artırılmalıdır.</param>
    public Task<CommandResult> RunAsync(
        CommandDefinition command,
        CancellationToken cancellationToken = default,
        IProgress<string>? progress = null,
        TimeSpan? timeout = null) =>
        RunAsync(command.Command, command.Shell, command.RequiresAdmin, null, cancellationToken, timeout, progress);

    /// <summary>
    /// Komutu verilen argümanlarla çalıştırır. Argümanlar ayrı bir listeye alınır,
    /// böylece komut enjeksiyonu önlenir (TASK-020).
    /// </summary>
    /// <remarks>
    /// Yönetici gerektiren komutlar için <c>runas</c> kullanılmaz: yükseltilmiş bir işlemin
    /// stdout/stderr'i üst işlem tarafından yakalanamaz. Uygulama yükseltilmemişse
    /// <see cref="CommandResult.RequiresElevation"/> ile döner; çağıran taraf kullanıcıya
    /// "Yönetici olarak yeniden başlat" seçeneği sunar (TASK-014).
    /// </remarks>
    public async Task<CommandResult> RunAsync(
        string command,
        CommandShell shell,
        bool requiresAdmin,
        IReadOnlyList<string>? arguments,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null,
        IProgress<string>? progress = null)
    {
        VerifyArguments(command, arguments);

        if (requiresAdmin && !SystemInformation.SystemInfoService.IsAdministrator())
        {
            return new CommandResult
            {
                ExitCode = -1,
                RequiresElevation = true,
                ErrorMessage = "Bu işlem yönetici yetkisi gerektirir."
            };
        }

        var fileName = shell == CommandShell.PowerShell ? "powershell.exe" : "cmd.exe";
        var startInfo = new ProcessStartInfo
        {
            FileName = fileName,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
            StandardOutputEncoding = Encoding.UTF8,
            StandardErrorEncoding = Encoding.UTF8
        };

        if (shell == CommandShell.Cmd)
        {
            startInfo.ArgumentList.Add("/d");
            startInfo.ArgumentList.Add("/s");
            startInfo.ArgumentList.Add("/c");
            startInfo.ArgumentList.Add(command);
        }
        else
        {
            startInfo.ArgumentList.Add("-NoProfile");
            startInfo.ArgumentList.Add("-NonInteractive");
            startInfo.ArgumentList.Add("-Command");
            startInfo.ArgumentList.Add(command);
        }

        if (arguments != null)
        {
            foreach (var arg in arguments)
            {
                startInfo.ArgumentList.Add(arg);
            }
        }

        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        var sw = Stopwatch.StartNew();

        try
        {
            using var process = new Process { StartInfo = startInfo };

            process.OutputDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lock (stdout)
                    {
                        stdout.AppendLine(e.Data);
                    }

                    progress?.Report(e.Data);
                }
            };
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data != null)
                {
                    lock (stderr)
                    {
                        stderr.AppendLine(e.Data);
                    }

                    progress?.Report(e.Data);
                }
            };

            if (!process.Start())
            {
                return new CommandResult
                {
                    ExitCode = -1,
                    ErrorMessage = "İşlem başlatılamadı."
                };
            }

            process.BeginOutputReadLine();
            process.BeginErrorReadLine();

            using var reg = cancellationToken.Register(() =>
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch
                {
                    // İşlem zaten kapanmış olabilir.
                }
            });

            var effectiveTimeout = timeout ?? DefaultTimeout;
            var waitTask = process.WaitForExitAsync(cancellationToken);
            var completed = await Task.WhenAny(waitTask, Task.Delay(effectiveTimeout, cancellationToken));

            if (completed != waitTask)
            {
                try
                {
                    if (!process.HasExited)
                    {
                        process.Kill(entireProcessTree: true);
                    }
                }
                catch
                {
                    // yoksay
                }

                await process.WaitForExitAsync();

                return new CommandResult
                {
                    TimedOut = true,
                    ExitCode = process.ExitCode,
                    StdOut = Snapshot(stdout),
                    StdErr = Snapshot(stderr),
                    Duration = sw.Elapsed,
                    ErrorMessage = $"Komut zaman aşımına uğradı ({effectiveTimeout.TotalSeconds:0} sn)."
                };
            }

            await waitTask;
            return new CommandResult
            {
                ExitCode = process.ExitCode,
                StdOut = Snapshot(stdout),
                StdErr = Snapshot(stderr),
                Duration = sw.Elapsed
            };
        }
        catch (OperationCanceledException)
        {
            return new CommandResult
            {
                Cancelled = true,
                ExitCode = -1,
                StdOut = Snapshot(stdout),
                StdErr = Snapshot(stderr),
                Duration = sw.Elapsed,
                ErrorMessage = "Komut kullanıcı tarafından iptal edildi."
            };
        }
        catch (Exception ex)
        {
            return new CommandResult
            {
                ExitCode = -1,
                StdOut = Snapshot(stdout),
                StdErr = Snapshot(stderr),
                Duration = sw.Elapsed,
                ErrorMessage = ex.Message
            };
        }
        finally
        {
            sw.Stop();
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

    /// <summary>
    /// Kullanıcıdan gelen serbest metin girdisinin shell argumenti olarak güvenliğini doğrular.
    /// Komut enjeksiyonuna yol açabilecek karakterleri engeller (TASK-020).
    /// </summary>
    private static void VerifyArguments(string command, IReadOnlyList<string>? arguments)
    {
        if (string.IsNullOrWhiteSpace(command))
        {
            throw new ArgumentException("Komut boş olamaz.");
        }

        static void CheckText(string value, string field)
        {
            if (value.IndexOfAny(new[] { '&', '|', ';', '<', '>', '(', ')', '`', '\r', '\n' }) >= 0)
            {
                throw new ArgumentException(
                    $"`{field}` alanı geçersiz karakterler içeriyor. Kabuk enjeksiyonu engellendi.");
            }
        }

        if (arguments != null)
        {
            foreach (var arg in arguments)
            {
                CheckText(arg, "argüman");
            }
        }
    }
}
