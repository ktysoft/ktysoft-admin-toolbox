using System.Management;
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
    public Task<DashboardInfo> GetDashboardInfoAsync() => Task.Run(GetDashboardInfo);

    private static DashboardInfo GetDashboardInfo()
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

                product = FixProductName(product, build);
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
            info.Ram = FormatBytes(GetTotalPhysicalMemory());
        }
        catch { }

        try { info.Uptime = TimeSpan.FromMilliseconds(Environment.TickCount64); } catch { }
        try
        {
            var masks = NetworkInterface.GetAllNetworkInterfaces()
                .Where(n => n.OperationalStatus == OperationalStatus.Up &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                            n.NetworkInterfaceType != NetworkInterfaceType.Tunnel);
            // Ağ geçidi olan bağdaştırıcı gerçek bağlantıdır; sanal olanlar geride kalır.
            var active = masks.OrderByDescending(n => n.GetIPProperties().GatewayAddresses.Count > 0).FirstOrDefault();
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

        return info;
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

    /// <summary>
    /// ProductName kayıt değeri Windows 11'de de "Windows 10" yazar; ayrım build numarasıyla yapılır.
    /// </summary>
    internal static string? FixProductName(string? product, string? build)
    {
        const int firstWindows11Build = 22000;
        return int.TryParse(build, out var number) && number >= firstWindows11Build
            ? product?.Replace("Windows 10", "Windows 11")
            : product;
    }

    /// <summary>
    /// Ekran başındaki kullanıcı. Uygulama başka bir yönetici hesabıyla yükseltildiyse
    /// Environment.UserName o hesabı verir; bu yüzden önce konsol oturumuna bakılır.
    /// </summary>
    private static string GetActiveUser()
    {
        try
        {
            using var searcher = new ManagementObjectSearcher("SELECT UserName FROM Win32_ComputerSystem");
            foreach (var item in searcher.Get())
            {
                using (item)
                {
                    if (item["UserName"]?.ToString() is { Length: > 0 } name)
                    {
                        return name[(name.LastIndexOf('\\') + 1)..];
                    }
                }
            }
        }
        catch
        {
            // WMI yoksa süreç kullanıcısı gösterilir.
        }

        return Environment.UserName;
    }

    private static double GetTotalPhysicalMemory() =>
        GetPhysicallyInstalledSystemMemory(out var kilobytes)
            ? kilobytes * 1024d
            : GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;

    [DllImport("kernel32.dll")]
    private static extern bool GetPhysicallyInstalledSystemMemory(out long totalKilobytes);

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
        return $"%{pct} ({FormatBytes(used)} / {FormatBytes(total)})";
    }

    /// <summary>
    /// Güvenlik duvarının etki alanı, özel ve ortak profillerini okur.
    /// netsh çıktısı Windows diline göre değiştiği için ayrıştırılmaz.
    /// </summary>
    private static ProtectionStatus GetFirewallStatus()
    {
        var type = Type.GetTypeFromProgID("HNetCfg.FwPolicy2");
        if (type == null || Activator.CreateInstance(type) is not { } policy)
        {
            return ProtectionStatus.Unknown;
        }

        try
        {
            int[] profiles = { 1, 2, 4 }; // NET_FW_PROFILE_TYPE2: Domain, Private, Public
            var enabled = profiles.Count(profile => type.InvokeMember(
                "FirewallEnabled", System.Reflection.BindingFlags.GetProperty, null, policy,
                new object[] { profile }) is true);

            return enabled == profiles.Length ? ProtectionStatus.Enabled
                : enabled == 0 ? ProtectionStatus.Disabled
                : ProtectionStatus.Partial;
        }
        finally
        {
            Marshal.FinalReleaseComObject(policy);
        }
    }

    private static ProtectionStatus GetDefenderStatus()
    {
        using var searcher = new ManagementObjectSearcher(
            @"root\Microsoft\Windows\Defender",
            "SELECT AntivirusEnabled, RealTimeProtectionEnabled FROM MSFT_MpComputerStatus");
        foreach (var item in searcher.Get())
        {
            using (item)
            {
                var antivirus = item["AntivirusEnabled"] is true;
                var realTime = item["RealTimeProtectionEnabled"] is true;
                return antivirus && realTime ? ProtectionStatus.Enabled
                    : antivirus ? ProtectionStatus.Partial
                    : ProtectionStatus.Disabled;
            }
        }

        return ProtectionStatus.Unknown;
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
