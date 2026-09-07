using System.Collections.ObjectModel;
using System.Diagnostics;
using KTYSoft.AdminTools.Core.Storage;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class StorageManagerViewModel : ObservableObject
{
    public StorageManagerViewModel()
    {
        RefreshCommand = new RelayCommand(_ => RefreshAsync(), () => !IsBusy);
        OpenDiskMgmtCommand = new RelayCommand(_ => OpenDiskManagement());
        _ = RefreshAsync();
    }

    public RelayCommand RefreshCommand { get; }
    public RelayCommand OpenDiskMgmtCommand { get; }

    public ObservableCollection<DiskInfo> Disks { get; } = new();
    public ObservableCollection<VolumeInfo> Volumes { get; } = new();

    private DiskInfo? _selectedDisk;
    public DiskInfo? SelectedDisk
    {
        get => _selectedDisk;
        set => SetProperty(ref _selectedDisk, value);
    }

    private bool _isBusy;
    public bool IsBusy
    {
        get => _isBusy;
        private set
        {
            if (SetProperty(ref _isBusy, value))
            {
                RefreshCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public void RefreshData()
    {
        _ = RefreshAsync();
    }

    public async Task RefreshAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        StatusText = LocalizationService.Instance["Common.Loading"];
        try
        {
            // WMI sorguları UI thread'ini dondurmasın diye arka planda çalışır.
            var disks = await Task.Run(StorageService.GetDisks);
            var volumes = await Task.Run(StorageService.GetVolumes);

            Disks.Clear();
            foreach (var d in disks)
            {
                Disks.Add(d);
            }

            Volumes.Clear();
            foreach (var v in volumes)
            {
                Volumes.Add(v);
            }

            SelectedDisk = Disks.FirstOrDefault();
            StatusText = Disks.Count == 0 && Volumes.Count == 0
                ? LocalizationService.Instance["Stor.NoData"]
                : $"{Disks.Count} disk, {Volumes.Count} birim";
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Depolama bilgileri alınamadı.", ex);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static void OpenDiskManagement()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "diskmgmt.msc",
                UseShellExecute = true
            });
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Disk yönetimi açılamadı — {ex.Message}");
        }
    }
}
