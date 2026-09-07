using System.Collections.Generic;
using System.Management;

namespace KTYSoft.AdminTools.Core.Storage;

public sealed class DiskInfo
{
    public int Number { get; init; }
    public string Model { get; init; } = string.Empty;
    public long Capacity { get; init; }
    public string BusType { get; init; } = string.Empty;
    public string Health { get; init; } = string.Empty;

    /// <summary>SMART özellikleri (varsa). Anahtar: özellik adı, Değer: (Current, Worst, Threshold, Raw).</summary>
    public Dictionary<string, (int Current, int Worst, int Threshold, string Raw)>? SmartAttributes { get; init; }
}

public sealed class VolumeInfo
{
    public string Drive { get; init; } = string.Empty;
    public string FileSystem { get; init; } = string.Empty;
    public long TotalSpace { get; init; }
    public long FreeSpace { get; init; }
    public long UsedSpace => TotalSpace - FreeSpace;
}

/// <summary>
/// Disk ve birim bilgilerini toplar (TASK-010).
/// </summary>
public static class StorageService
{
    public static IReadOnlyList<DiskInfo> GetDisks()
    {
        var result = new List<DiskInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT Index, Model, Size, InterfaceType, Status FROM Win32_DiskDrive");
            var healthMap = GetPhysicalDiskHealth();
            var smartMap = GetSmartAttributes();

            foreach (var obj in searcher.Get())
            {
                try
                {
                    var number = obj["Index"] != null && int.TryParse(obj["Index"].ToString(), out var parsedIndex)
                        ? parsedIndex : 0;

                    var status = obj["Status"]?.ToString() ?? "Unknown";

                    result.Add(new DiskInfo
                    {
                        Number = number,
                        Model = obj["Model"]?.ToString() ?? "Unknown",
                        Capacity = obj["Size"] is ulong size ? (long)size : 0,
                        BusType = obj["InterfaceType"]?.ToString() ?? "Unknown",
                        Health = healthMap.TryGetValue(number, out var h) ? h : MapWin32Status(status),
                        SmartAttributes = smartMap.TryGetValue(number, out var smart) ? smart : null
                    });
                }
                catch
                {
                    // Bu disk alınamadı, atla.
                }
            }
        }
        catch
        {
            // Disk bilgileri alınamadı.
        }

        return result;
    }

    public static IReadOnlyList<VolumeInfo> GetVolumes()
    {
        var result = new List<VolumeInfo>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                "SELECT DeviceID, FileSystem, Size, FreeSpace FROM Win32_LogicalDisk WHERE DriveType=3");

            foreach (var obj in searcher.Get())
            {
                try
                {
                    result.Add(new VolumeInfo
                    {
                        Drive = obj["DeviceID"]?.ToString() ?? "?",
                        FileSystem = obj["FileSystem"]?.ToString() ?? "Unknown",
                        TotalSpace = obj["Size"] is ulong size ? (long)size : 0,
                        FreeSpace = obj["FreeSpace"] is ulong free ? (long)free : 0
                    });
                }
                catch
                {
                    // Bu birim alınamadı, atla.
                }
            }
        }
        catch
        {
            // Birim bilgileri alınamadı.
        }

        if (result.Count == 0)
        {
            result.AddRange(GetVolumesFromDriveInfo());
        }

        return result.OrderBy(v => v.Drive).ToList();
    }

    /// <summary>
    /// WMI erişilemezse .NET DriveInfo yedeği: sabit sürücüleri listeler.
    /// </summary>
    private static List<VolumeInfo> GetVolumesFromDriveInfo()
    {
        var result = new List<VolumeInfo>();
        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.DriveType != DriveType.Fixed)
                    {
                        continue;
                    }

                    result.Add(new VolumeInfo
                    {
                        Drive = drive.Name.TrimEnd('\\'),
                        FileSystem = drive.IsReady ? drive.DriveFormat : "Unknown",
                        TotalSpace = drive.IsReady ? drive.TotalSize : 0,
                        FreeSpace = drive.IsReady ? drive.TotalFreeSpace : 0
                    });
                }
                catch
                {
                    // Bu sürücü alınamadı, atla.
                }
            }
        }
        catch
        {
            // Sürücü listesi alınamadı.
        }

        return result;
    }

    private static Dictionary<int, string> GetPhysicalDiskHealth()
    {
        var map = new Dictionary<int, string>();
        try
        {
            var scope = new ManagementScope(@"root\Microsoft\Windows\Storage");
            scope.Connect();
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DeviceNumber, HealthStatus FROM MSFT_PhysicalDisk"));
            foreach (var obj in searcher.Get())
            {
                try
                {
                    if (int.TryParse(obj["DeviceNumber"]?.ToString(), out var deviceNumber))
                    {
                        map[deviceNumber] = NormalizeHealth(obj["HealthStatus"]?.ToString());
                    }
                }
                catch { /* ignore */ }
            }
        }
        catch { /* Storage namespace'i erişilemezse sustur */ }

        return map;
    }

    /// <summary>
    /// Sağlık durumunu UI dönüştürücünün (DiskHealthToTextConverter) tanıdığı
    /// kanonik jetonlara indirger: Healthy / Warning / Error / Degraded /
    /// Pred Fail / Unhealthy / Unknown. Yerelleştirme UI katmanında yapılır.
    /// </summary>
    private static string MapWin32Status(string status) => NormalizeHealth(status);

    private static string NormalizeHealth(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "Unknown";
        }

        var v = value.Trim();
        return v switch
        {
            "0" or "Healthy" or "OK" or "Sağlıklı" => "Healthy",
            "1" or "Warning" => "Warning",
            "Error" or "Hata" => "Error",
            "Degraded" or "Bozulmuş" or "Boşulmuş" => "Degraded",
            "Pred Fail" or "Öngörülen Hata" => "Pred Fail",
            "2" or "Unhealthy" => "Unhealthy",
            _ => "Unknown"
        };
    }

    /// <summary>
    /// SMART özelliklerini Win32_DiskDrive üzerinden okur (admin gerektirmeyebilir).
    /// </summary>
    private static Dictionary<int, Dictionary<string, (int Current, int Worst, int Threshold, string Raw)>> GetSmartAttributes()
    {
        var map = new Dictionary<int, Dictionary<string, (int, int, int, string)>>();
        try
        {
            var scope = new ManagementScope(@"root\Microsoft\Windows\Storage");
            scope.Connect();
            using var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT DeviceNumber, SerialNumber FROM MSFT_PhysicalDisk"));
            foreach (var disk in searcher.Get())
            {
                try
                {
                    if (int.TryParse(disk["DeviceNumber"]?.ToString(), out var deviceNumber))
                    {
                        var smartDict = new Dictionary<string, (int, int, int, string)>();
                        try
                        {
                            using var attrSearcher = new ManagementObjectSearcher(scope,
                                new ObjectQuery($"SELECT * FROM MSFT_PhysicalDiskAttribute WHERE DeviceNumber={deviceNumber}"));
                            foreach (var attr in attrSearcher.Get())
                            {
                                try
                                {
                                    var name = attr["AttributeName"]?.ToString() ?? $"Attr{attr["AttributeId"]}";
                                    var current = attr["CurrentValue"] != null && int.TryParse(attr["CurrentValue"].ToString(), out var cur)
                                        ? cur : 0;
                                    var worst = attr["WorstValue"] != null && int.TryParse(attr["WorstValue"].ToString(), out var worstVal)
                                        ? worstVal : 0;
                                    var threshold = attr["ThresholdValue"] != null && int.TryParse(attr["ThresholdValue"].ToString(), out var thr)
                                        ? thr : 0;
                                    var raw = attr["RawValue"]?.ToString() ?? "0";
                                    smartDict[name] = (current, worst, threshold, raw);
                                }
                                catch { /* attr okunamadı */ }
                            }
                        }
                        catch { /* SMART sorgulanamadı */ }

                        if (smartDict.Count > 0)
                        {
                            map[deviceNumber] = smartDict;
                        }
                    }
                }
                catch { /* disk işlenemedi */ }
            }
        }
        catch { /* Storage namespace'i erişilemezse sustur */ }

        return map;
    }
}