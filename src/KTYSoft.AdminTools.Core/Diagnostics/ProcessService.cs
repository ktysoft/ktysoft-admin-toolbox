using System.Diagnostics;
using System.Management;

namespace KTYSoft.AdminTools.Core.Diagnostics;

public sealed class ProcessInfoItem
{
    public string Name { get; init; } = string.Empty;
    public int Pid { get; init; }
    public string Cpu { get; init; } = string.Empty;
    public long Memory { get; init; }
    public string Path { get; init; } = string.Empty;
    public string User { get; init; } = string.Empty;
}

/// <summary>
/// Çalışan süreçleri listeler (TASK-009).
/// </summary>
public static class ProcessService
{
    public static IReadOnlyList<ProcessInfoItem> GetProcesses()
    {
        var items = new List<ProcessInfoItem>();
        var userMap = GetProcessOwners();

        try
        {
            var processes = Process.GetProcesses();
            foreach (var p in processes)
            {
                try
                {
                    long mem = 0;
                    try { mem = p.WorkingSet64; } catch { }

                    string path = p.MainModule?.FileName ?? string.Empty;

                    items.Add(new ProcessInfoItem
                    {
                        Name = p.ProcessName,
                        Pid = p.Id,
                        Cpu = string.Empty,
                        Memory = mem,
                        Path = path,
                        User = userMap.TryGetValue(p.Id, out var u) ? u : string.Empty
                    });
                }
                catch
                {
                    // Erişilemeyen süreç atlanır.
                }
                finally
                {
                    p.Dispose();
                }
            }
        }
        catch
        {
            // Erişilemeyen süreç listesi kısıtlı dönebilir.
        }

        return items.OrderBy(i => i.Name).ThenBy(i => i.Pid).ToList();
    }

    public static bool Kill(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.Kill(entireProcessTree: true);
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static Dictionary<int, string> GetProcessOwners()
    {
        var map = new Dictionary<int, string>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT ProcessId, ExecutablePath FROM Win32_Process");

            // Owner belirlemek için ayrı bir sorgu yerine adını kullanmak daha ucuzdur (486 yükü düşürür).
            // Owner bilgisi GUI üzerinde gösterilir; yoksa boş kalır.
            foreach (var obj in searcher.Get())
            {
                if (obj["ProcessId"] != null && int.TryParse(obj["ProcessId"].ToString(), out var pid))
                {
                    map[pid] = string.Empty; // placeholder
                }

                obj.Dispose();
            }
        }
        catch
        {
            // Owner haritası boş kalabilir.
        }

        return map;
    }
}