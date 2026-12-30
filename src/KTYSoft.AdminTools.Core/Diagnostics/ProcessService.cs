using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;

namespace KTYSoft.AdminTools.Core.Diagnostics;

public sealed class ProcessInfoItem
{
    public string Name { get; init; } = string.Empty;
    public int Pid { get; init; }

    /// <summary>Tüm çekirdeklere oranla işlemci kullanımı (%). Okunamazsa null.</summary>
    public double? Cpu { get; init; }

    public long Memory { get; init; }
    public string Path { get; init; } = string.Empty;
    public string User { get; init; } = string.Empty;
}

public enum KillResult
{
    Killed,
    NotFound,
    Protected,
    Failed
}

/// <summary>
/// Çalışan süreçleri listeler (TASK-009).
/// </summary>
public static class ProcessService
{
    private static readonly TimeSpan CpuSampleTime = TimeSpan.FromMilliseconds(500);

    // Sonlandırılırsa Windows mavi ekran verir ya da oturum kapanır.
    private static readonly HashSet<string> CriticalProcesses = new(StringComparer.OrdinalIgnoreCase)
    {
        "Idle", "System", "Registry", "Memory Compression", "smss", "csrss", "wininit", "winlogon", "services", "lsass"
    };

    /// <summary>
    /// Tüm süreçleri döner; yolu ya da kullanıcısı okunamayan süreç listeden atılmaz.
    /// İşlemci ölçümü için kısa süre bekler, UI thread'inden çağrılmamalıdır.
    /// </summary>
    public static IReadOnlyList<ProcessInfoItem> GetProcesses()
    {
        var processes = Process.GetProcesses();
        try
        {
            var before = processes.ToDictionary(p => p.Id, GetCpuTime);
            var clock = Stopwatch.StartNew();
            Thread.Sleep(CpuSampleTime);

            var userNames = new Dictionary<string, string>();
            return processes
                .Select(p => CreateItem(p, before[p.Id], clock, userNames))
                .OfType<ProcessInfoItem>()
                .OrderBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(i => i.Pid)
                .ToList();
        }
        finally
        {
            foreach (var p in processes)
            {
                p.Dispose();
            }
        }
    }

    /// <param name="expectedName">
    /// Listedeki ad. PID bu arada başka bir sürece geçtiyse yanlış süreç sonlandırılmaz.
    /// </param>
    public static KillResult Kill(int pid, string expectedName)
    {
        if (CriticalProcesses.Contains(expectedName))
        {
            return KillResult.Protected;
        }

        try
        {
            using var p = Process.GetProcessById(pid);
            if (!string.Equals(p.ProcessName, expectedName, StringComparison.OrdinalIgnoreCase))
            {
                return KillResult.NotFound;
            }

            p.Kill();
            return KillResult.Killed;
        }
        catch (ArgumentException)
        {
            return KillResult.NotFound;
        }
        catch (InvalidOperationException)
        {
            return KillResult.NotFound;
        }
        catch (Win32Exception)
        {
            return KillResult.Failed;
        }
    }

    private static ProcessInfoItem? CreateItem(
        Process p, TimeSpan? cpuBefore, Stopwatch clock, Dictionary<string, string> userNames)
    {
        try
        {
            double? cpu = null;
            if (cpuBefore is { } start && GetCpuTime(p) is { } end)
            {
                cpu = Math.Clamp((end - start) / clock.Elapsed / Environment.ProcessorCount * 100, 0, 100);
            }

            var (path, user) = GetPathAndUser(p.Id, userNames);
            return new ProcessInfoItem
            {
                Name = p.ProcessName,
                Pid = p.Id,
                Cpu = cpu,
                Memory = p.WorkingSet64,
                Path = path,
                User = user
            };
        }
        catch (InvalidOperationException)
        {
            // Süreç ölçüm sırasında kapandı.
            return null;
        }
    }

    private static TimeSpan? GetCpuTime(Process p)
    {
        try
        {
            return p.Id == 0 ? null : p.TotalProcessorTime;
        }
        catch
        {
            return null;
        }
    }

    private static (string Path, string User) GetPathAndUser(int pid, Dictionary<string, string> userNames)
    {
        // Sınırlı sorgu hakkı, MainModule'ün erişemediği süreçlerin çoğunda da yeterlidir.
        var handle = OpenProcess(ProcessQueryLimitedInformation, false, pid);
        if (handle == IntPtr.Zero)
        {
            return (string.Empty, string.Empty);
        }

        try
        {
            var buffer = new StringBuilder(1024);
            var size = buffer.Capacity;
            var path = QueryFullProcessImageName(handle, 0, buffer, ref size) ? buffer.ToString() : string.Empty;
            return (path, GetUser(handle, userNames));
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static string GetUser(IntPtr process, Dictionary<string, string> userNames)
    {
        if (!OpenProcessToken(process, TokenQuery, out var token))
        {
            return string.Empty;
        }

        try
        {
            using var identity = new WindowsIdentity(token);
            var sid = identity.User?.Value ?? string.Empty;
            if (!userNames.TryGetValue(sid, out var name))
            {
                name = identity.Name;
                userNames[sid] = name;
            }

            return name;
        }
        catch
        {
            return string.Empty;
        }
        finally
        {
            CloseHandle(token);
        }
    }

    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint TokenQuery = 0x0008;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode, EntryPoint = "QueryFullProcessImageNameW")]
    private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder path, ref int size);

    [DllImport("advapi32.dll", SetLastError = true)]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

    [DllImport("kernel32.dll")]
    private static extern bool CloseHandle(IntPtr handle);
}
