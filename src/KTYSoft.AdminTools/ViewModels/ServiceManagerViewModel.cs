using System.Collections.ObjectModel;
using KTYSoft.AdminTools.Core.Services;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class ServiceManagerViewModel : ObservableObject
{
    public ServiceManagerViewModel()
    {
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync(), () => !IsBusy);
        StartCommand = Action(WindowsServiceService.Start, null, "Svc.Started");
        StopCommand = Action(WindowsServiceService.Stop, "Svc.ConfirmStop", "Svc.Stopped");
        RestartCommand = Action(WindowsServiceService.Restart, "Svc.ConfirmRestart", "Svc.Restarted");
        OpenConsoleCommand = new RelayCommand(_ => OpenServicesConsole());

        _ = RefreshAsync();
    }

    public ObservableCollection<ServiceItem> Services { get; } = new();

    public RelayCommand RefreshCommand { get; }
    public RelayCommand StartCommand { get; }
    public RelayCommand StopCommand { get; }
    public RelayCommand RestartCommand { get; }
    public RelayCommand OpenConsoleCommand { get; }

    private ServiceItem? _selectedService;
    public ServiceItem? SelectedService
    {
        get => _selectedService;
        set
        {
            if (SetProperty(ref _selectedService, value))
            {
                RaiseCommands();
            }
        }
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RaiseCommands();
            }
        }
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private void RaiseCommands()
    {
        RefreshCommand.RaiseCanExecuteChanged();
        StartCommand.RaiseCanExecuteChanged();
        StopCommand.RaiseCanExecuteChanged();
        RestartCommand.RaiseCanExecuteChanged();
    }

    private async Task RefreshAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusText = LocalizationService.Instance["Common.Loading"];
        try
        {
            await LoadAsync();
            StatusText = string.Format(LocalizationService.Instance["Svc.Count"], Services.Count);
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Servis listesi alınamadı.", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task LoadAsync()
    {
        var items = await Task.Run(WindowsServiceService.GetAll);
        var selected = SelectedService?.Name;
        Services.Clear();
        foreach (var s in items)
        {
            Services.Add(s);
        }

        SelectedService = Services.FirstOrDefault(s => s.Name == selected);
    }

    private RelayCommand Action(Action<string> action, string? confirmKey, string doneKey) =>
        new(async _ => await RunAsync(action, confirmKey, doneKey), () => SelectedService != null && !IsBusy);

    private async Task RunAsync(Action<string> action, string? confirmKey, string doneKey)
    {
        var loc = LocalizationService.Instance;
        if (IsBusy || SelectedService is not { } item
            || !DialogService.EnsureElevated(requiresAdmin: true, item.DisplayName)
            || (confirmKey != null && !DialogService.Confirm(loc[confirmKey], item.DisplayName)))
        {
            return;
        }

        IsBusy = true;
        StatusText = loc["Common.Working"];
        try
        {
            // Durum değişimi 30 sn sürebilir; UI donmasın diye arka planda beklenir.
            await Task.Run(() => action(item.Name));
            await LoadAsync();
            StatusText = string.Format(loc[doneKey], item.DisplayName);
        }
        catch (Exception ex)
        {
            StatusText = $"{loc["Svc.ActionFailed"]} {(ex.InnerException ?? ex).Message}";
            App.Logger?.Warning($"Servis işlemi başarısız: {item.Name} — {ex.Message}");
        }
        finally
        {
            IsBusy = false;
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
