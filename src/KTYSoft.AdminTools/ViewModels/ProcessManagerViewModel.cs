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
        RefreshCommand = new RelayCommand(_ => RefreshProcesses());
        KillCommand = new RelayCommand(item => Kill((ProcessInfoItem)item!));
        OpenLocationCommand = new RelayCommand(item => OpenLocation((ProcessInfoItem)item!));

        RefreshProcesses();
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand KillCommand { get; }
    public RelayCommand OpenLocationCommand { get; }

    public ObservableCollection<ProcessInfoItem> Processes { get; } = new();

    private ProcessInfoItem? _selected;
    public ProcessInfoItem? Selected
    {
        get => _selected;
        set => SetProperty(ref _selected, value);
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
        private set => SetProperty(ref _isLoading, value);
    }

    public void RefreshProcesses()
    {
        IsLoading = true;
        try
        {
            var items = ProcessService.GetProcesses();
            Processes.Clear();
            foreach (var p in items)
            {
                Processes.Add(p);
            }

            StatusText = $"{Processes.Count} işlem";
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

    private void Kill(ProcessInfoItem item)
    {
        if (item == null)
        {
            return;
        }

        if (!DialogService.Confirm(
                $"{LocalizationService.Instance["Proc.ConfirmKill"]}{Environment.NewLine}{item.Name} (PID {item.Pid})",
                item.Name,
                Core.Models.CommandRisk.Dangerous))
        {
            return;
        }

        if (ProcessService.Kill(item.Pid))
        {
            Processes.Remove(item);
            StatusText = $"{item.Name} sonlandırıldı.";
        }
        else
        {
            StatusText = $"{LocalizationService.Instance["Proc.ActionFailed"]} {item.Name}";
        }
    }

    private static void OpenLocation(ProcessInfoItem item)
    {
        if (item == null || string.IsNullOrWhiteSpace(item.Path))
        {
            return;
        }

        var dir = Path.GetDirectoryName(item.Path);
        if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = $"/select,\"{item.Path}\"",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                App.Logger?.Warning($"İşlem konumu açılamadı: {item.Name} — {ex.Message}");
            }
        }
    }
}