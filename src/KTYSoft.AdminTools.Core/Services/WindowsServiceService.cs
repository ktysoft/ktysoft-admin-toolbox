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
    public static IEnumerable<ServiceItem> GetAll()
    {
        return ServiceController.GetServices()
            .Select(s => new ServiceItem
            {
                Name = s.ServiceName,
                DisplayName = s.DisplayName,
                Status = s.Status.ToString(),
                StartupType = GetStartupType(s)
            })
            .OrderBy(s => s.DisplayName);
    }

    public static ServiceItem? Get(string serviceName)
    {
        var svc = ServiceController.GetServices().FirstOrDefault(s =>
            string.Equals(s.ServiceName, serviceName, StringComparison.OrdinalIgnoreCase));
        return svc == null
            ? null
            : new ServiceItem
            {
                Name = svc.ServiceName,
                DisplayName = svc.DisplayName,
                Status = svc.Status.ToString(),
                StartupType = GetStartupType(svc)
            };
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

    public static string Start(string serviceName)
    {
        using var svc = new ServiceController(serviceName);
        if (svc.Status == ServiceControllerStatus.Running)
        {
            return "AlreadyRunning";
        }

        svc.Start();
        svc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
        return "Started";
    }

    public static string Stop(string serviceName)
    {
        using var svc = new ServiceController(serviceName);
        if (svc.Status == ServiceControllerStatus.Stopped)
        {
            return "AlreadyStopped";
        }

        svc.Stop();
        svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
        return "Stopped";
    }

    public static string Restart(string serviceName)
    {
        using var svc = new ServiceController(serviceName);
        if (svc.Status == ServiceControllerStatus.Running)
        {
            svc.Stop();
            svc.WaitForStatus(ServiceControllerStatus.Stopped, TimeSpan.FromSeconds(30));
        }

        svc.Start();
        svc.WaitForStatus(ServiceControllerStatus.Running, TimeSpan.FromSeconds(30));
        return "Restarted";
    }
}