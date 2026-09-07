using System.Diagnostics;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using System.Security.Principal;
using Microsoft.Win32;

namespace KTYSoft.AdminTools.Core.SystemInformation;

/// <summary>
/// Sistem özet bilgilerini toplar (TASK-002, TASK-014).
/// </summary>
public sealed class SystemInfoService
{
    /// <summary>
    /// Dashboard için sistem özetini toplar. Hiçbir kullanıcı verisi dışarı gönderilmez.
    /// Sistemin yüklenmemesi için değerler tek seferde okunur.
    /// </summary>
    public Task<DashboardInfo> GetDashboardInfoAsync()
    {
        var info = new DashboardInfo();

        try { info.ComputerName = Environment.MachineName; } catch { }
        try { info.WindowsVersion = Environment.OSVersion.VersionString; } catch { }
        try { info.Architecture = RuntimeInformation.OSArchitecture.ToString(); } catch { }
        try { info.IsAdministrator = IsAdministrator(); } catch { }
        try { info.ActiveUser = GetActiveUser(); } catch { }

        try
        {
            using var os = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
            if (os != null)
            {
                var product = os.GetValue("ProductName")?.ToString();
                var display = os.GetValue("DisplayVersion")?.ToString();
                var build = os.GetValue("CurrentBuildNumber")?.ToString();
                var ubr = os.GetValue("UBR")?.ToString();

                info.WindowsVersion = string.IsNullOrEmpty(display)
                    ? product ?? "Unknown"
                    : $"{product} ({display})";
                if (build != null)
                {
                    info.WindowsBuild = string.IsNullOrEmpty(ubr) ? build : $"{build}.{ubr}";
                }
            }
        }
        catch { }

        try
        {
            using var cpu = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
            info.Cpu = cpu?.GetValue("ProcessorNameString")?.ToString()?.Trim() ?? "Unknown";
        }
        catch { }

        try
        {
            var total = GetTotalPhysicalMemory();
            info.Ram = $"{total / 1024 / 1024} GB";
        }
        catch { }

        try { info.Uptime = GetUptime(); } catch { }
        try
        {
            var masks = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Tunnel);
            var active = masks.FirstOrDefault();
            if (active != null)
            {
                var props = active.GetIPProperties();
                var ip = props.UnicastAddresses.FirstOrDefault(a =>
                    a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork);
                info.LocalIp = ip?.Address.ToString() ?? "N/A";
                info.MacAddress = string.IsNullOrEmpty(active.GetPhysicalAddress().ToString())
                    ? "N/A"
                    : string.Join(":", active.GetPhysicalAddress().GetAddressBytes().Select(b => b.ToString("X2")));
                info.HasNetwork = true;
                info.NetworkStatus = active.OperationalStatus.ToString();
            }
            else
            {
                info.NetworkStatus = "Disconnected";
            }
        }
        catch { }

        try
        {
            var usage = GetDiskUsageSummary();
            info.DiskUsage = usage;
        }
        catch { }

        try { info.FirewallStatus = GetFirewallStatus(); } catch { }
        try { info.DefenderStatus = GetDefenderStatus(); } catch { }

        return Task.FromResult(info);
    }

    public static bool IsAdministrator()
    {
        try
        {
            using var identity = WindowsIdentity.GetCurrent();
            var principal = new WindowsPrincipal(identity);
            return principal.IsInRole(WindowsBuiltInRole.Administrator);
        }
        catch
        {
            return false;
        }
    }

    private static string GetActiveUser()
    {
        try
        {
            var session = System.Diagnostics.Process.GetProcessesByName("explorer")
                .FirstOrDefault();
            return session != null
                ? session.StartInfo.UserName ?? Environment.UserName
                : Environment.UserName;
        }
        catch
        {
            return Environment.UserName;
        }
    }

    private static ulong GetTotalPhysicalMemory()
    {
        try
        {
            var bytes = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            return bytes > 0 ? (ulong)bytes : 0;
        }
        catch
        {
            return 0;
        }
    }

    private static string GetUptime()
    {
        var ts = TimeSpan.FromMilliseconds(Environment.TickCount64);
        return ts.Days > 0
            ? $"{ts.Days} d {ts.Hours} h {ts.Minutes} m"
            : $"{ts.Hours} h {ts.Minutes} m";
    }

    private static string GetDiskUsageSummary()
    {
        var drives = DriveInfo.GetDrives().Where(d => d.IsReady && d.DriveType == DriveType.Fixed);
        double total = 0, free = 0;
        foreach (var d in drives)
        {
            try
            {
                total += d.TotalSize;
                free += d.TotalFreeSpace;
            }
            catch { }
        }

        if (total <= 0)
        {
            return "N/A";
        }

        var used = total - free;
        var pct = (int)(used * 100 / total);
        return $"{pct}% used ({FormatBytes(used)} / {FormatBytes(total)})";
    }

    private static string GetFirewallStatus()
    {
        try
        {
            using var proc = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "netsh",
                Arguments = "advfirewall show allprofiles state",
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });
            if (proc == null)
            {
                return "Unknown";
            }

            var output = proc.StandardOutput.ReadToEnd();
            proc.WaitForExit(5000);
            return output.Contains("ON", StringComparison.OrdinalIgnoreCase)
                ? "Enabled"
                : output.Contains("OFF", StringComparison.OrdinalIgnoreCase) ? "Disabled" : "Unknown";
        }
        catch
        {
            return "Unknown";
        }
    }

    private static string GetDefenderStatus()
    {
        try
        {
            using var subKey = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows Defender");
            if (subKey == null)
            {
                return "Unknown";
            }

            return subKey.GetValue("DisableAntiSpyware") is int v && v == 1 ? "Disabled" : "Enabled";
        }
        catch
        {
            return "Unknown";
        }
    }

    internal static string FormatBytes(double bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB" };
        var magnitude = 0;
        while (bytes >= 1024 && magnitude < units.Length - 1)
        {
            bytes /= 1024;
            magnitude++;
        }

        return $"{bytes:0.##} {units[magnitude]}";
    }
}