using System.Diagnostics;
using System.Management;

namespace KTYSoft.AdminTools.Core.Users;

public sealed class LocalUserItem
{
    public string Username { get; init; } = string.Empty;
    public bool Enabled { get; init; }
    public string Description { get; init; } = string.Empty;
    public string LastLogon { get; init; } = string.Empty;
}

public sealed class LocalGroupItem
{
    public string Name { get; init; } = string.Empty;
    public string Description { get; init; } = string.Empty;
    public List<string> Members { get; set; } = new();
}

/// <summary>
/// Yerel kullanıcı ve grup bilgilerini toplar (TASK-011).
/// Değişiklikler ilk sürümde yapılmaz; yalnızca görüntüleme + ilgili araçlara erişim.
/// WMI erişilemezse (yetki/Windows sürüm farkı) net.exe çıktısı yedek olarak kullanılır,
/// böylece sayfa boş kalmak yerine veri gösterir.
/// </summary>
public static class LocalUsersService
{
    private static readonly TimeSpan NetTimeout = TimeSpan.FromSeconds(5);

    public static IReadOnlyList<LocalUserItem> GetUsers()
    {
        try
        {
            var items = GetUsersFromWmi();
            if (items.Count > 0)
            {
                return items;
            }
        }
        catch
        {
            // WMI erişilemezse net.exe yedeğine düş.
        }

        return GetUsersFromNet();
    }

    public static IReadOnlyList<LocalGroupItem> GetGroups()
    {
        IReadOnlyList<LocalGroupItem> groups;
        try
        {
            groups = GetGroupsFromWmi();
        }
        catch
        {
            groups = GetGroupsFromNet();
        }

        if (groups.Count == 0)
        {
            groups = GetGroupsFromNet();
        }

        // Üye bilgileri grup başına ayrı sorgu ister; her grup kendi hatasını yutar,
        // böylece tek bir grup sayfanın tamamını bozamaz.
        foreach (var group in groups)
        {
            try
            {
                group.Members = GetGroupMembers(group.Name);
            }
            catch
            {
                group.Members = new List<string>();
            }
        }

        return groups.OrderBy(g => g.Name).ToList();
    }

    private static List<LocalUserItem> GetUsersFromWmi()
    {
        var items = new List<LocalUserItem>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Disabled, Description FROM Win32_UserAccount WHERE LocalAccount=True");
        foreach (var obj in searcher.Get())
        {
            using (obj)
            {
                items.Add(new LocalUserItem
                {
                    Username = obj["Name"]?.ToString() ?? "?",
                    Enabled = obj["Disabled"] == null || !(bool)obj["Disabled"],
                    Description = obj["Description"]?.ToString() ?? string.Empty,
                    LastLogon = "N/A"
                });
            }
        }

        return items.OrderBy(u => u.Username).ToList();
    }

    private static List<LocalUserItem> GetUsersFromNet()
    {
        var items = new List<LocalUserItem>();
        foreach (var name in RunNetAndParseNames("user"))
        {
            items.Add(new LocalUserItem
            {
                Username = name,
                Enabled = true,
                Description = string.Empty,
                LastLogon = "N/A"
            });
        }

        return items.OrderBy(u => u.Username).ToList();
    }

    private static List<LocalGroupItem> GetGroupsFromWmi()
    {
        var items = new List<LocalGroupItem>();
        using var searcher = new ManagementObjectSearcher(
            "SELECT Name, Description FROM Win32_Group WHERE LocalAccount=True");
        foreach (var obj in searcher.Get())
        {
            using (obj)
            {
                items.Add(new LocalGroupItem
                {
                    Name = obj["Name"]?.ToString() ?? "?",
                    Description = obj["Description"]?.ToString() ?? string.Empty
                });
            }
        }

        return items;
    }

    private static List<LocalGroupItem> GetGroupsFromNet()
    {
        var items = new List<LocalGroupItem>();
        foreach (var name in RunNetAndParseNames("localgroup"))
        {
            items.Add(new LocalGroupItem
            {
                Name = name,
                Description = string.Empty
            });
        }

        return items;
    }

    private static List<string> GetGroupMembers(string groupName)
    {
        if (string.IsNullOrWhiteSpace(groupName))
        {
            return new List<string>();
        }

        return RunNetAndParseNames($"localgroup \"{groupName}\"");
    }

    /// <summary>
    /// net.exe çıktısındaki kesikli çizgi ayracından sonraki adları toplar.
    /// net user / net localgroup / net localgroup "X" biçimlerinin tamamını kapsar:
    /// adlar tek sütun ya da çok sütunlu olabilir, alt bilgi satırları atlanır.
    /// </summary>
    private static List<string> RunNetAndParseNames(string arguments)
    {
        var names = new List<string>();
        var output = RunNet(arguments);
        if (string.IsNullOrEmpty(output))
        {
            return names;
        }

        var lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
        var start = Array.FindIndex(lines, l => l.TrimStart().StartsWith("---", StringComparison.Ordinal));
        if (start < 0)
        {
            return names;
        }

        for (var i = start + 1; i < lines.Length; i++)
        {
            var line = lines[i].Trim();
            if (line.Length == 0
                || line.StartsWith("---", StringComparison.Ordinal)
                || IsFooterLine(line))
            {
                continue;
            }

            // Çok sütunlu listelerde satır başına birden fazla ad olabilir.
            foreach (var token in line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var name = token.Trim();
                if (!string.IsNullOrEmpty(name) && !IsFooterLine(name))
                {
                    names.Add(name);
                }
            }
        }

        return names;
    }

    private static bool IsFooterLine(string line) =>
        line.StartsWith("The command", StringComparison.OrdinalIgnoreCase)
        || line.Contains("completed successfully", StringComparison.OrdinalIgnoreCase)
        || line.Contains("tamamland", StringComparison.OrdinalIgnoreCase);

    private static string RunNet(string arguments)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = "net.exe",
                Arguments = arguments,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            using var proc = Process.Start(psi);
            if (proc == null)
            {
                return string.Empty;
            }

            var output = proc.StandardOutput.ReadToEnd();
            if (!proc.WaitForExit(NetTimeout))
            {
                try { proc.Kill(entireProcessTree: true); } catch { }
                return string.Empty;
            }

            return output;
        }
        catch
        {
            return string.Empty;
        }
    }
}
