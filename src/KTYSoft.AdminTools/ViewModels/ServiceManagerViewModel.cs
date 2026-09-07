using System.Collections.ObjectModel;
using KTYSoft.AdminTools.Core.Services;
using KTYSoft.AdminTools.Core.SystemInformation;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class ServiceManagerViewModel : ObservableObject
{
    public ServiceManagerViewModel()
    {
        RefreshCommand = new RelayCommand(_ => RefreshServices());
        StartCommand = new RelayCommand(item => Start((ServiceItem)item!));
        StopCommand = new RelayCommand(item => Stop((ServiceItem)item!));
        RestartCommand = new RelayCommand(item => Restart((ServiceItem)item!));
        OpenConsoleCommand = new RelayCommand(_ => OpenServicesConsole());

        RefreshServices();
    }

    public ObservableCollection<ServiceItem> Services { get; } = new();

    public bool IsAdmin => SystemInfoService.IsAdministrator();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand RestartCommand { get; }
    public RelayCommand OpenConsoleCommand { get; }

    private ServiceItem? _selectedService;
    public ServiceItem? SelectedService
    {
        get => _selectedService;
        set => SetProperty(ref _selectedService, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public void RefreshServices()
    {
        Services.Clear();
        try
        {
            foreach (var s in WindowsServiceService.GetAll())
            {
                Services.Add(s);
            }

            StatusText = $"{Services.Count} servis";
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Servis listesi alınamadı.", ex);
        }
    }

    private void Start(ServiceItem item)
    {
        if (item == null)
        {
            return;
        }

        try
        {
            var result = WindowsServiceService.Start(item.Name);
            StatusText = result;
            RefreshServices();
        }
        catch (Exception ex)
        {
            StatusText = $"{LocalizationService.Instance["Svc.ActionFailed"]} {ex.Message}";
            App.Logger?.Warning($"Servis başlatılamadı: {item.Name} — {ex.Message}");
        }
    }

    private void Stop(ServiceItem item)
    {
        if (item == null)
        {
            return;
        }

        if (!DialogService.Confirm(LocalizationService.Instance["Svc.ConfirmStop"], item.DisplayName))
        {
            return;
        }

        try
        {
            var result = WindowsServiceService.Stop(item.Name);
            StatusText = result;
            RefreshServices();
        }
        catch (Exception ex)
        {
            StatusText = $"{LocalizationService.Instance["Svc.ActionFailed"]} {ex.Message}";
            App.Logger?.Warning($"Servis durdurulamadı: {item.Name} — {ex.Message}");
        }
    }

    private void Restart(ServiceItem item)
    {
        if (item == null)
        {
            return;
        }

        if (!DialogService.Confirm(LocalizationService.Instance["Svc.ConfirmRestart"], item.DisplayName))
        {
            return;
        }

        try
        {
            var result = WindowsServiceService.Restart(item.Name);
            StatusText = result;
            RefreshServices();
        }
        catch (Exception ex)
        {
            StatusText = $"{LocalizationService.Instance["Svc.ActionFailed"]} {ex.Message}";
            App.Logger?.Warning($"Servis yeniden başlatılamadı: {item.Name} — {ex.Message}");
        }
    }

    private void OpenServicesConsole()
    {
        var (ok, error) = Core.WindowsTools.WindowsToolsService.Launch("services.msc");
        if (!ok)
        {
            StatusText = error ?? LocalizationService.Instance["Err.ToolFailed"];
            App.Logger?.Error($"Servisler konsolu açılamadı: {error}");
        }
    }
}