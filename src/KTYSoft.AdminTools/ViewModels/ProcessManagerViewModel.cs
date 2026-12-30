using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using KTYSoft.AdminTools.Core.Diagnostics;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class ProcessManagerViewModel : ObservableObject
{
    public ProcessManagerViewModel()
    {
        RefreshCommand = new RelayCommand(async _ => await RefreshAsync(), () => !IsLoading);
        KillCommand = new RelayCommand(_ => Kill(), () => Selected != null);
        OpenLocationCommand = new RelayCommand(_ => OpenLocation(), () => File.Exists(Selected?.Path));

        _ = RefreshAsync();
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand KillCommand { get; }
    public RelayCommand OpenLocationCommand { get; }

    public ObservableCollection<ProcessInfoItem> Processes { get; } = new();

    private ProcessInfoItem? _selected;
    public ProcessInfoItem? Selected
    {
        get => _selected;
        set
        {
            if (SetProperty(ref _selected, value))
            {
                KillCommand.RaiseCanExecuteChanged();
                OpenLocationCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private bool _isLoading;
    public bool IsLoading
    {
        get => _isLoading;
        private set
        {
            if (SetProperty(ref _isLoading, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public async Task RefreshAsync()
    {
        if (IsLoading)
        {
            return;
        }

        var loc = LocalizationService.Instance;
        IsLoading = true;
        StatusText = loc["Common.Loading"];
        try
        {
            var items = await Task.Run(ProcessService.GetProcesses);
            var selectedPid = Selected?.Pid;
            Processes.Clear();
            foreach (var p in items)
            {
                Processes.Add(p);
            }

            Selected = Processes.FirstOrDefault(p => p.Pid == selectedPid);
            StatusText = string.Format(loc["Proc.Count"], Processes.Count);
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("İşlem listesi alınamadı.", ex);
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void Kill()
    {
        if (Selected is not { } item)
        {
            return;
        }

        var loc = LocalizationService.Instance;
        if (!DialogService.Confirm(
                $"{loc["Proc.ConfirmKill"]}{Environment.NewLine}{item.Name} (PID {item.Pid})",
                item.Name,
                Core.Models.CommandRisk.Dangerous))
        {
            return;
        }

        var result = ProcessService.Kill(item.Pid, item.Name);
        if (result is KillResult.Killed or KillResult.NotFound)
        {
            Processes.Remove(item);
        }

        StatusText = result switch
        {
            KillResult.Killed => string.Format(loc["Proc.Killed"], item.Name),
            KillResult.NotFound => string.Format(loc["Proc.NotFound"], item.Name),
            KillResult.Protected => string.Format(loc["Proc.Protected"], item.Name),
            _ => $"{loc["Proc.ActionFailed"]} {item.Name}"
        };
    }

    private void OpenLocation()
    {
        if (Selected is not { } item || !File.Exists(item.Path))
        {
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "explorer.exe",
                Arguments = $"/select,\"{item.Path}\"",
                UseShellExecute = true
            })?.Dispose();
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"İşlem konumu açılamadı: {item.Name} — {ex.Message}");
        }
    }
}
