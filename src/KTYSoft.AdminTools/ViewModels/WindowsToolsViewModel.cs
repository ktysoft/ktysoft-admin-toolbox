using System.Collections.ObjectModel;
using System.Windows;
using KTYSoft.AdminTools.Core.WindowsTools;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class WindowsToolItem : ObservableObject
{
    public required string Command { get; init; }
    public required string NameKey { get; init; }
    public required string Glyph { get; init; }
    public bool RequiresAdmin { get; init; }

    public string DisplayName => LocalizationService.Instance[NameKey];

    public void NotifyDisplayNameChanged() => OnPropertyChanged(nameof(DisplayName));
}

public sealed class WindowsToolsViewModel : ObservableObject
{
    public WindowsToolsViewModel()
    {
        OpenCommand = new RelayCommand(item => Open((WindowsToolItem)item!));
        LocalizationService.Instance.PropertyChanged += (_, _) => RefreshTitles();
    }

    public RelayCommand OpenCommand { get; }

    public ObservableCollection<WindowsToolItem> Items { get; } = new();

    private string? _message;
    public string? Message
    {
        get => _message;
        private set => SetProperty(ref _message, value);
    }

    private bool _hasMessage;
    public bool HasMessage
    {
        get => _hasMessage;
        private set => SetProperty(ref _hasMessage, value);
    }

    private void Open(WindowsToolItem item)
    {
        var (ok, error) = WindowsToolsService.Launch(item.Command);
        if (!ok)
        {
            Message = error;
            HasMessage = true;
            App.Logger?.Error($"Windows aracı başlatılamadı: {item.Command} — {error}");
        }
        else
        {
            Message = null;
            HasMessage = false;
        }
    }

    private void RefreshTitles()
    {
        foreach (var item in Items)
        {
            item.NotifyDisplayNameChanged();
        }
    }

    public void Initialize()
    {
        if (Items.Count > 0)
        {
            return;
        }

        (string Cmd, string Key, string Glyph, bool Admin)[] defs =
        {
            // Glyph kodları Segoe MDL2 Assets fontunda mevcut olmalıdır.
            ("compmgmt.msc", "Tools.Name.CompMgmt", "\uE770", true),   // System
            ("devmgmt.msc", "Tools.Name.DevMgmt", "\uE772", true),     // Devices
            ("diskmgmt.msc", "Tools.Name.DiskMgmt", "\uEDA2", true),   // HardDrive
            ("eventvwr.msc", "Tools.Name.EventVwr", "\uE7BA", true),   // Warning
            ("services.msc", "Tools.Name.Services", "\uE950", true),   // Processing
            ("taskschd.msc", "Tools.Name.TaskSched", "\uE823", true),  // Recent
            ("regedit.exe", "Tools.Name.RegEdit", "\uE943", false),    // Code
            ("secpol.msc", "Tools.Name.SecPol", "\uE72E", true),       // Lock
            ("gpedit.msc", "Tools.Name.GPed", "\uE8F1", true),         // Library
            ("msconfig", "Tools.Name.MsConfig", "\uE713", true),       // Settings
            ("msinfo32", "Tools.Name.MsInfo", "\uE946", false),        // Info
            ("resmon", "Tools.Name.ResMon", "\uE9D9", false),          // Diagnostic
            ("perfmon", "Tools.Name.PerfMon", "\uE9D2", false),        // AreaChart
            ("wf.msc", "Tools.Name.Wf", "\uEA18", true)                // Shield
        };

        foreach (var d in defs)
        {
            Items.Add(new WindowsToolItem
            {
                Command = d.Cmd,
                NameKey = d.Key,
                Glyph = d.Glyph,
                RequiresAdmin = d.Admin
            });
        }
    }
}