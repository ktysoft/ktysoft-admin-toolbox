namespace KTYSoft.AdminTools.Core.SystemInformation;

/// <summary>
/// Dashboard'da gösterilen özet sistem bilgileri (TASK-002).
/// </summary>
public sealed class DashboardInfo
{
    public string ComputerName { get; set; } = string.Empty;
    public string WindowsVersion { get; set; } = string.Empty;
    public string WindowsBuild { get; set; } = string.Empty;
    public string Cpu { get; set; } = string.Empty;
    public string Ram { get; set; } = string.Empty;
    public string Architecture { get; set; } = string.Empty;
    public string Uptime { get; set; } = string.Empty;
    public string ActiveUser { get; set; } = string.Empty;
    public string LocalIp { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public string DiskUsage { get; set; } = string.Empty;
    public string NetworkStatus { get; set; } = string.Empty;
    public string FirewallStatus { get; set; } = string.Empty;
    public string DefenderStatus { get; set; } = string.Empty;
    public bool IsAdministrator { get; set; }
    public bool HasNetwork { get; set; }
}