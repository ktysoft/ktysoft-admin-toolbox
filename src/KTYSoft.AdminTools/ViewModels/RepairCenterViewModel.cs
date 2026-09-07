using System.Collections.ObjectModel;
using KTYSoft.AdminTools.Core.CommandExecution;
using KTYSoft.AdminTools.Core.Repair;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class RepairOperationItem : ObservableObject
{
    public required Core.Repair.RepairOperation Operation { get; init; }
    public string DisplayName => LocalizationService.Instance[Operation.NameKey];
    public string DisplayDescription => LocalizationService.Instance[Operation.DescriptionKey];
    public string Command => Operation.Command;
    public Core.Models.CommandRisk Risk => Operation.Risk;
    public bool RequiresAdmin => Operation.RequiresAdmin;
    public bool RequiresRestart => Operation.RequiresRestart;

    public void NotifyLocalizedChanged()
    {
        OnPropertyChanged(nameof(DisplayName));
        OnPropertyChanged(nameof(DisplayDescription));
    }
}

/// <summary>
/// Windows Onarım Merkezi ViewModel'i (TASK-012).
/// </summary>
public sealed class RepairCenterViewModel : ObservableObject
{
    // sfc /scannow ve DISM RestoreHealth dakikalar sürebilir; varsayılan 120 sn yetersizdir.
    private static readonly TimeSpan RepairTimeout = TimeSpan.FromMinutes(60);

    private readonly CommandRunner _runner = new();
    private readonly System.Text.StringBuilder _liveOutput = new();
    private CancellationTokenSource? _cts;

    public RepairCenterViewModel()
    {
        RunCommand = new RelayCommand(async _ => await RunSelectedAsync());
        CancelCommand = new RelayCommand(_ => _cts?.Cancel(), () => IsRunning);
        RefreshLocalized();

        foreach (var op in RepairCatalog.Operations)
        {
            Operations.Add(new RepairOperationItem { Operation = op });
        }
    }

    public ObservableCollection<RepairOperationItem> Operations { get; } = new();
    public RelayCommand RunCommand { get; }
    public RelayCommand CancelCommand { get; }

    private RepairOperationItem? _selected;
    public RepairOperationItem? Selected
    {
        get => _selected;
        set => SetProperty(ref _selected, value);
    }

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                CancelCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _output = string.Empty;
    public string Output
    {
        get => _output;
        private set => SetProperty(ref _output, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private async Task RunSelectedAsync()
    {
        if (Selected == null)
        {
            return;
        }

        var operation = Selected.Operation;
        var loc = LocalizationService.Instance;

        // Yükseltilmemişse çalıştırma; kullanıcıya yönetici olarak yeniden başlatma seçeneği sun.
        if (!DialogService.EnsureElevated(operation.RequiresAdmin, Selected.DisplayName))
        {
            return;
        }

        if (!DialogService.Confirm(
                $"{loc["Rpr.Confirm"]}{Environment.NewLine}{operation.Command}",
                Selected.DisplayName,
                operation.Risk))
        {
            return;
        }

        IsRunning = true;
        _cts = new CancellationTokenSource();
        _liveOutput.Clear();
        Output = string.Empty;
        StatusText = $"> {operation.Command}";

        try
        {
            var cmd = new Core.Models.CommandDefinition
            {
                Name = operation.NameKey,
                Command = operation.Command,
                Shell = Core.Models.CommandShell.Cmd,
                Risk = operation.Risk,
                RequiresAdmin = operation.RequiresAdmin,
                RequiresRestart = operation.RequiresRestart
            };

            // Progress<T> UI thread'inde (SynchronizationContext) çağrılır; satırlar geldikçe ekrana yazılır.
            var progress = new Progress<string>(line =>
            {
                _liveOutput.AppendLine(line);
                Output = _liveOutput.ToString();
            });

            var result = await _runner.RunAsync(cmd, _cts.Token, progress, RepairTimeout);

            // Son durum: birleşik çıktı + hata mesajı (varsa)
            var final = result.CombinedOutput;
            if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                final = string.IsNullOrEmpty(final)
                    ? result.ErrorMessage
                    : $"{final}{Environment.NewLine}{Environment.NewLine}[{result.ErrorMessage}]";
            }

            Output = final;

            StatusText = result switch
            {
                { Cancelled: true } => loc["Err.OperationCancelled"],
                { TimedOut: true } => loc["Err.Timeout"],
                _ => $"{loc["Common.ExitCode"]}: {result.ExitCode}  |  {loc["Common.Duration"]}: {result.Duration.TotalSeconds:0} sn"
            };

            if (result.ExitCode == 0 && operation.RequiresRestart)
            {
                StatusText += $"  |  {loc["Common.RequiresRestart"]}";
            }
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Onarım işlemi çalıştırılamadı.", ex);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            IsRunning = false;
        }
    }

    private void RefreshLocalized()
    {
        foreach (var item in Operations)
        {
            item.NotifyLocalizedChanged();
        }
    }
}