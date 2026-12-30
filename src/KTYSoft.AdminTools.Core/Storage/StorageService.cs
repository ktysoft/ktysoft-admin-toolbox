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

    /// <summary>
    /// Windows'un sürücüden okuduğu güvenilirlik sayaçları (SMART). Yönetici yetkisi ister;
    /// okunamazsa boştur. Anahtar, MSFT_StorageReliabilityCounter özellik adıdır.
    /// </summary>
    public IReadOnlyList<KeyValuePair<string, string>> Reliability { get; init; } = Array.Empty<KeyValuePair<string, string>>();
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
            var physicalDisks = GetPhysicalDisks();

            foreach (var obj in searcher.Get())
            {
                try
                {
                    var number = obj["Index"] != null && int.TryParse(obj["Index"].ToString(), out var parsedIndex)
                        ? parsedIndex : 0;

                    physicalDisks.TryGetValue(number, out var physical);
                    var status = obj["Status"]?.ToString() ?? "Unknown";

                    result.Add(new DiskInfo
                    {
                        Number = number,
                        Model = obj["Model"]?.ToString() ?? "Unknown",
                        Capacity = obj["Size"] is ulong size ? (long)size : 0,
                        BusType = physical?.BusType ?? obj["InterfaceType"]?.ToString() ?? "Unknown",
                        Health = physical?.Health ?? NormalizeHealth(status),
                        Reliability = physical?.Reliability ?? Array.Empty<KeyValuePair<string, string>>()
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

    private sealed record PhysicalDisk(
        string Health, string? BusType, IReadOnlyList<KeyValuePair<string, string>> Reliability);

    private static readonly string[] ReliabilityProperties =
    {
        "Temperature", "Wear", "PowerOnHours", "StartStopCycleCount",
        "ReadErrorsTotal", "ReadErrorsUncorrected", "WriteErrorsTotal", "WriteErrorsUncorrected"
    };

    /// <summary>MSFT_PhysicalDisk kayıtları; anahtar disk numarasıdır (DeviceId).</summary>
    private static Dictionary<int, PhysicalDisk> GetPhysicalDisks()
    {
        var map = new Dictionary<int, PhysicalDisk>();
        try
        {
            using var searcher = new ManagementObjectSearcher(
                @"root\Microsoft\Windows\Storage", "SELECT * FROM MSFT_PhysicalDisk");
            foreach (var item in searcher.Get())
            {
                using var disk = (ManagementObject)item;
                if (int.TryParse(disk["DeviceId"]?.ToString(), out var number))
                {
                    map[number] = new PhysicalDisk(
                        NormalizeHealth(disk["HealthStatus"]?.ToString()),
                        MapBusType(disk["BusType"]),
                        GetReliability(disk));
                }
            }
        }
        catch
        {
            // Depolama ad alanı yoksa Win32_DiskDrive bilgisi kullanılır.
        }

        return map;
    }

    private static List<KeyValuePair<string, string>> GetReliability(ManagementObject disk)
    {
        var values = new List<KeyValuePair<string, string>>();
        try
        {
            foreach (var item in disk.GetRelated("MSFT_StorageReliabilityCounter"))
            {
                using (item)
                {
                    foreach (var name in ReliabilityProperties)
                    {
                        if (item[name]?.ToString() is { Length: > 0 } value)
                        {
                            values.Add(new(name, value));
                        }
                    }
                }
            }
        }
        catch
        {
            // Yönetici yetkisi yoksa ya da sürücü desteklemiyorsa sayaçlar gösterilmez.
        }

        return values;
    }

    private static string? MapBusType(object? value) => Convert.ToInt32(value ?? 0) switch
    {
        1 => "SCSI",
        3 => "ATA",
        7 => "USB",
        8 => "RAID",
        9 => "iSCSI",
        10 => "SAS",
        11 => "SATA",
        12 => "SD",
        13 => "MMC",
        15 => "Virtual",
        17 => "NVMe",
        _ => null
    };

    /// <summary>
    /// Sağlık durumunu UI dönüştürücünün (DiskHealthToTextConverter) tanıdığı
    /// kanonik jetonlara indirger. Yerelleştirme UI katmanında yapılır.
    /// </summary>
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
}
