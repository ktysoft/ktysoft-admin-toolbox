namespace KTYSoft.AdminTools.Core.Repair;

public sealed class RepairOperation
{
    public required string Id { get; init; }
    public required string NameKey { get; init; }
    public required string DescriptionKey { get; init; }
    public required string Command { get; init; }
    public required string Shell { get; init; } = "cmd";
    public Models.CommandRisk Risk { get; init; }
    public bool RequiresAdmin { get; init; } = true;
    public bool RequiresRestart { get; init; }
}

/// <summary>
/// Windows onarım içeriği (TASK-012). İşlem tanımları + güvenli komutlar.
/// Hiçbir işlem veri silmez; yalnızca teşhis/onarım içindir.
/// </summary>
public static class RepairCatalog
{
    public static readonly IReadOnlyList<RepairOperation> Operations = new List<RepairOperation>
    {
        new()
        {
            Id = "sfc", NameKey = "Rpr.Op.Sfc", DescriptionKey = "Rpr.SfcDesc",
            Command = "sfc /scannow", Shell = "cmd",
            Risk = Models.CommandRisk.Warning, RequiresAdmin = true, RequiresRestart = false
        },
        new()
        {
            Id = "dism-check", NameKey = "Rpr.Op.DismCheck", DescriptionKey = "Rpr.DismCheckDesc",
            Command = "DISM /Online /Cleanup-Image /CheckHealth", Shell = "cmd",
            Risk = Models.CommandRisk.Safe, RequiresAdmin = true, RequiresRestart = false
        },
        new()
        {
            Id = "dism-scan", NameKey = "Rpr.Op.DismScan", DescriptionKey = "Rpr.DismScanDesc",
            Command = "DISM /Online /Cleanup-Image /ScanHealth", Shell = "cmd",
            Risk = Models.CommandRisk.Safe, RequiresAdmin = true, RequiresRestart = false
        },
        new()
        {
            Id = "dism-restore", NameKey = "Rpr.Op.DismRestore", DescriptionKey = "Rpr.DismRestoreDesc",
            Command = "DISM /Online /Cleanup-Image /RestoreHealth", Shell = "cmd",
            Risk = Models.CommandRisk.Warning, RequiresAdmin = true, RequiresRestart = false
        },
        new()
        {
            Id = "chkdsk", NameKey = "Rpr.Op.ChkDsk", DescriptionKey = "Rpr.ChkDskDesc",
            Command = "chkdsk C: /scan", Shell = "cmd",
            Risk = Models.CommandRisk.Warning, RequiresAdmin = true, RequiresRestart = false
        },
        new()
        {
            Id = "netsh-reset", NameKey = "Rpr.Op.NetshReset", DescriptionKey = "Rpr.NetshDesc",
            Command = "netsh winsock reset && netsh int ip reset", Shell = "cmd",
            Risk = Models.CommandRisk.Warning, RequiresAdmin = true, RequiresRestart = true
        }
    };
}