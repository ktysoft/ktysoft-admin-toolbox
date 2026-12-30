using System.ServiceProcess;

namespace KTYSoft.AdminTools.Core.Services;

public sealed class ServiceItem
{
    public string Name { get; init; } = string.Empty;
    public string DisplayName { get; init; } = string.Empty;
    public string Status { get; init; } = string.Empty;
    public string StartupType { get; init; } = string.Empty;
}

/// <summary>
/// Windows servislerini listeler ve başlat/durdur/yeniden başlat işlemleri yapar (TASK-008).
/// Riskli işlemlerde onay UI katmanında istenir.
/// </summary>
public sealed class WindowsServiceService
{
    private static readonly TimeSpan StatusTimeout = TimeSpan.FromSeconds(30);

    public static IReadOnlyList<ServiceItem> GetAll()
    {
        var items = new List<ServiceItem>();
        foreach (var service in ServiceController.GetServices())
        {
            using (service)
            {
                try
                {
                    items.Add(new ServiceItem
                    {
                        Name = service.ServiceName,
                        DisplayName = service.DisplayName,
                        Status = service.Status.ToString(),
                        StartupType = GetStartupType(service)
                    });
                }
                catch (InvalidOperationException)
                {
                    // Servis listeleme sırasında kaldırıldı.
                }
            }
        }

        return items.OrderBy(s => s.DisplayName, StringComparer.CurrentCultureIgnoreCase).ToList();
    }

    private static string GetStartupType(ServiceController service)
    {
        try
        {
            return service.StartType.ToString();
        }
        catch
        {
            return "Unknown";
        }
    }

    /// <remarks>Servis durumu değişene kadar bekler; UI thread'inden çağrılmamalıdır.</remarks>
    public static void Start(string serviceName)
    {
        using var service = new ServiceController(serviceName);
        StartAndWait(service);
    }

    /// <summary>Servisi, ona bağlı çalışan servislerle birlikte durdurur.</summary>
    public static void Stop(string serviceName)
    {
        using var service = new ServiceController(serviceName);
        StopAndWait(service);
    }

    /// <summary>
    /// Servisi yeniden başlatır. Durdurma sırasında kapanan bağlı servisler de geri açılır.
    /// </summary>
    public static void Restart(string serviceName)
    {
        using var service = new ServiceController(serviceName);
        var dependents = service.DependentServices
            .Where(d => d.Status == ServiceControllerStatus.Running)
            .ToList();

        StopAndWait(service);
        StartAndWait(service);
        foreach (var dependent in dependents)
        {
            using (dependent)
            {
                dependent.Refresh();
                StartAndWait(dependent);
            }
        }
    }

    private static void StartAndWait(ServiceController service)
    {
        if (service.Status is not (ServiceControllerStatus.Running or ServiceControllerStatus.StartPending))
        {
            service.Start();
        }

        service.WaitForStatus(ServiceControllerStatus.Running, StatusTimeout);
    }

    private static void StopAndWait(ServiceController service)
    {
        if (service.Status is not (ServiceControllerStatus.Stopped or ServiceControllerStatus.StopPending))
        {
            service.Stop();
        }

        service.WaitForStatus(ServiceControllerStatus.Stopped, StatusTimeout);
    }
}
