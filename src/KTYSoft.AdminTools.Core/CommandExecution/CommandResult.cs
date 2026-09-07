using System.Diagnostics;
using System.Text;

namespace KTYSoft.AdminTools.Core.CommandExecution;

/// <summary>
/// Bir komutun çalıştırılmasının sonucu.
/// </summary>
public sealed class CommandResult
{
    public int ExitCode { get; set; }
    public string StdOut { get; set; } = string.Empty;
    public string StdErr { get; set; } = string.Empty;
    public TimeSpan Duration { get; set; }
    public bool TimedOut { get; set; }
    public bool Cancelled { get; set; }

    /// <summary>
    /// Komut yönetici yetkisi gerektiriyor ancak uygulama yükseltilmemiş; komut çalıştırılmadı.
    /// </summary>
    public bool RequiresElevation { get; set; }

    public string? ErrorMessage { get; set; }
    public string CombinedOutput
    {
        get
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrEmpty(StdOut))
            {
                sb.AppendLine(StdOut.TrimEnd('\r', '\n'));
            }

            if (!string.IsNullOrEmpty(StdErr))
            {
                if (sb.Length > 0)
                {
                    sb.AppendLine();
                }

                sb.Append("[STDERR]").AppendLine().AppendLine(StdErr.TrimEnd('\r', '\n'));
            }

            return sb.ToString().TrimEnd('\r', '\n');
        }
    }
}
