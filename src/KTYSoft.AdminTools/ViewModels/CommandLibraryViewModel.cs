using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using KTYSoft.AdminTools.Core.CommandExecution;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class CategoryItem
{
    public required string Value { get; init; }
    public required string Title { get; init; }
}

public sealed class CommandLibraryViewModel : ObservableObject
{
    private readonly CommandRunner _runner = new();
    private CancellationTokenSource? _cts;
    private readonly List<OutputEntry> _allOutput = new();
    private string _selectedCategory = "*";

    public CommandLibraryViewModel()
    {
        RunCommandCommand = new RelayCommand(async _ => await RunSelectedAsync());
        CancelRunCommand = new RelayCommand(_ => _cts?.Cancel(), () => IsRunning);
        ToggleFavoriteCommand = new RelayCommand(item => ToggleFavorite((CommandDefinition)item!));
        CopyCommandTextCommand = new RelayCommand(_ =>
        {
            if (SelectedCommand != null)
            {
                Clipboard.SetText(SelectedCommand.Command);
            }
        });

        // Output viewer
        CopyOutputCommand = new RelayCommand(_ => CopyOutput(), () => Output.Count > 0);
        SelectAllOutputCommand = new RelayCommand(_ => SelectAllOutput(), () => Output.Count > 0);
        ClearOutputCommand = new RelayCommand(_ => ClearOutput(), () => Output.Count > 0);
        SaveOutputCommand = new RelayCommand(_ => SaveOutput(), () => Output.Count > 0);

        // History
        ClearHistoryCommand = new RelayCommand(_ => ClearHistory());

        LocalizationService.Instance.PropertyChanged += (_, _) => RefreshLocalizedTexts();

        InitCategories();
        RefreshCommands();
    }

    public ObservableCollection<CategoryItem> Categories { get; } = new();
    public ObservableCollection<CommandDefinition> Commands { get; } = new();
    public ObservableCollection<OutputEntry> Output { get; } = new();
    public ObservableCollection<HistoryEntry> History { get; } = new();

    public RelayCommand RunCommandCommand { get; }
    public RelayCommand CancelRunCommand { get; }
    public RelayCommand ToggleFavoriteCommand { get; }
    public RelayCommand CopyCommandTextCommand { get; }

    public RelayCommand CopyOutputCommand { get; }
    public RelayCommand SelectAllOutputCommand { get; }
    public RelayCommand ClearOutputCommand { get; }
    public RelayCommand SaveOutputCommand { get; }
    public RelayCommand ClearHistoryCommand { get; }

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
            {
                CancelRunCommand.RaiseCanExecuteChanged();
                RunCommandCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _searchText = string.Empty;
    public string SearchText
    {
        get => _searchText;
        set
        {
            if (SetProperty(ref _searchText, value))
            {
                RefreshCommands();
            }
        }
    }

    private string _outputSearchText = string.Empty;
    public string OutputSearchText
    {
        get => _outputSearchText;
        set
        {
            if (SetProperty(ref _outputSearchText, value))
            {
                ApplyOutputFilter();
            }
        }
    }

    private CategoryItem? _selectedCategoryItem;
    public CategoryItem? SelectedCategoryItem
    {
        get => _selectedCategoryItem;
        set
        {
            if (SetProperty(ref _selectedCategoryItem, value))
            {
                _selectedCategory = value?.Value ?? "*";
                RefreshCommands();
            }
        }
    }

    private CommandDefinition? _selectedCommand;
    public CommandDefinition? SelectedCommand
    {
        get => _selectedCommand;
        set => SetProperty(ref _selectedCommand, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool HasNoResults
    {
        get => Commands.Count == 0;
    }

    private void InitCategories()
    {
        var loc = LocalizationService.Instance;
        Categories.Clear();
        Categories.Add(new CategoryItem { Value = "*", Title = loc["Lib.All"] });
        Categories.Add(new CategoryItem { Value = "★", Title = loc["Lib.Favorites"] });
        foreach (var cat in App.Commands.Categories)
        {
            Categories.Add(new CategoryItem { Value = cat, Title = CategoryLocalizer.Localize(cat) });
        }

        SelectedCategoryItem = Categories.FirstOrDefault();
    }

    private void RefreshCommands()
    {
        Commands.Clear();
        IReadOnlyList<CommandDefinition> source;

        if (_selectedCategory == "★")
        {
            source = App.Commands.Commands
                .Where(c => App.UserState.IsFavorite(c.Id))
                .ToList();
        }
        else if (_selectedCategory == "*")
        {
            source = App.Commands.Commands;
        }
        else
        {
            source = App.Commands.ByCategory(_selectedCategory);
        }

        foreach (var cmd in source)
        {
            cmd.IsFavorite = App.UserState.IsFavorite(cmd.Id);
            if (Match(cmd))
            {
                Commands.Add(cmd);
            }
        }

        OnPropertyChanged(nameof(HasNoResults));
    }

    private bool Match(CommandDefinition cmd)
    {
        if (string.IsNullOrWhiteSpace(SearchText))
        {
            return true;
        }

        var q = SearchText.Trim();
        return Contains(cmd.Name, q) ||
               Contains(cmd.Description, q) ||
               Contains(cmd.Category, q) ||
               Contains(cmd.Command, q) ||
               cmd.Tags.Any(t => Contains(t, q));
    }

    private static bool Contains(string? value, string q)
        => value != null && value.Contains(q, StringComparison.OrdinalIgnoreCase);

    private async Task RunSelectedAsync()
    {
        var cmd = SelectedCommand;
        if (cmd == null)
        {
            StatusText = LocalizationService.Instance["Lib.NoSelection"];
            return;
        }

        // Yönetici gerektiren komut: uygulama yükseltilmemişse yeniden başlatma seçeneği sun (TASK-014).
        if (!DialogService.EnsureElevated(cmd.RequiresAdmin, cmd.Name))
        {
            return;
        }

        if (cmd.Risk != CommandRisk.Safe && !IsRunning)
        {
            var confirmed = DialogService.Confirm(
                $"{LocalizationService.Instance["Lib.ConfirmRun"]}{Environment.NewLine}{cmd.Command}",
                cmd.Risk.ToString(),
                cmd.Risk);
            if (!confirmed)
            {
                return;
            }
        }

        IsRunning = true;
        _cts = new CancellationTokenSource();
        StatusText = string.Empty;
        AppendOutput($"> {cmd.Command}", OutputKind.Information);

        try
        {
            var result = await _runner.RunAsync(cmd, _cts.Token);

            if (result.Cancelled)
            {
                AppendOutput($"[İPTAL] {LocalizationService.Instance["Err.OperationCancelled"]}", OutputKind.Warning);
            }
            else if (result.TimedOut)
            {
                AppendOutput($"[ZAMAN AŞIMI] {LocalizationService.Instance["Err.Timeout"]}", OutputKind.Error);
            }
            else if (!string.IsNullOrEmpty(result.ErrorMessage))
            {
                AppendOutput($"[HATA] {result.ErrorMessage}", OutputKind.Error);
            }

            AppendOutputStd("STDOUT", result.StdOut, OutputKind.Information);
            AppendOutputStd("STDERR", result.StdErr, OutputKind.Error);

            var exitKind = result.ExitCode == 0 ? OutputKind.Success : OutputKind.Error;
            AppendOutput($"{LocalizationService.Instance["Common.ExitCode"]}: {result.ExitCode}",
                exitKind);
            AppendOutput($"{LocalizationService.Instance["Common.Duration"]}: {result.Duration.TotalSeconds:0.00} sn",
                OutputKind.Information);

            App.UserState.AddHistory(new HistoryEntry
            {
                Date = DateTime.Now,
                Command = cmd.Command,
                CommandId = cmd.Id,
                Category = cmd.Category,
                ExitCode = result.ExitCode,
                Duration = result.Duration
            });
            RefreshHistory();

            if (result.ExitCode != 0)
            {
                App.Logger?.Warning(
                    $"Komut çıkış kodu {result.ExitCode} ile bitti: {cmd.Command}");
            }
        }
        catch (Exception ex)
        {
            AppendOutput(ex.Message, OutputKind.Error);
            App.Logger?.Error("Komut çalıştırma hatası.", ex);
        }
        finally
        {
            _cts.Dispose();
            _cts = null;
            IsRunning = false;
        }
    }

    private void AppendOutput(string text, OutputKind kind)
    {
        var entry = new OutputEntry(text, kind);
        _allOutput.Add(entry);
        if (PassesFilter(entry))
        {
            Output.Add(entry);
        }

        CopyOutputCommand.RaiseCanExecuteChanged();
        SelectAllOutputCommand.RaiseCanExecuteChanged();
        ClearOutputCommand.RaiseCanExecuteChanged();
        SaveOutputCommand.RaiseCanExecuteChanged();
    }

    private bool PassesFilter(OutputEntry entry) =>
        string.IsNullOrWhiteSpace(OutputSearchText) ||
        entry.Text.Contains(OutputSearchText.Trim(), StringComparison.OrdinalIgnoreCase);

    private void AppendOutputStd(string label, string text, OutputKind kind)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        AppendOutput($"[{label}]", kind);
        foreach (var line in text.Split('\n'))
        {
            var trimmed = line.TrimEnd('\r');
            if (!string.IsNullOrWhiteSpace(trimmed))
            {
                AppendOutput(trimmed, kind);
            }
        }
    }

    private void ApplyOutputFilter()
    {
        foreach (var entry in _allOutput)
        {
            entry.IsVisible = PassesFilter(entry);
        }
    }

    private void CopyOutput()
    {
        try
        {
            var text = string.Join(Environment.NewLine,
                Output.Where(o => o.IsVisible).Select(o => o.Text));
            if (!string.IsNullOrWhiteSpace(text))
            {
                Clipboard.SetText(text);
                StatusText = "Kopyalandı.";
            }
        }
        catch (Exception ex)
        {
            App.Logger?.Error("Pano kopyalama hatası.", ex);
        }
    }

    private void SelectAllOutput()
    {
        // ListBox seçimi View tarafında gerçekleştirilir (isVisible listesinin tamamı).
        StatusText = $"Görünen satır: {Output.Count(o => o.IsVisible)}";
    }

    private void ClearOutput()
    {
        _allOutput.Clear();
        Output.Clear();
        ApplyOutputFilter();
    }

    private void SaveOutput()
    {
        var dlg = new Microsoft.Win32.SaveFileDialog
        {
            Title = LocalizationService.Instance["Out.SaveDialogTitle"],
            Filter = "Metin dosyası (*.txt)|*.txt|Tüm dosyalar (*.*)|*.*",
            DefaultExt = ".txt",
            FileName = $"admintoolbox-output-{DateTime.Now:yyyyMMdd-HHmmss}.txt"
        };

        if (dlg.ShowDialog() == true)
        {
            try
            {
                var text = string.Join(Environment.NewLine,
                    _allOutput.Where(o => o.IsVisible).Select(o => o.Text));
                File.WriteAllText(dlg.FileName, text);
                StatusText = LocalizationService.Instance["Out.Saved"];
            }
            catch (Exception ex)
            {
                DialogService.ShowError(ex.Message);
                App.Logger?.Error("Çıktı kaydedilemedi.", ex);
            }
        }
    }

    private void ToggleFavorite(CommandDefinition cmd)
    {
        var isFav = App.UserState.ToggleFavorite(cmd.Id);
        cmd.IsFavorite = isFav;
        if (_selectedCategory == "★")
        {
            RefreshCommands();
        }
    }

    private void ClearHistory()
    {
        if (DialogService.Confirm(LocalizationService.Instance["Lib.ConfirmClearHistory"],
                LocalizationService.Instance["Lib.ClearHistory"]))
        {
            App.UserState.ClearHistory();
            RefreshHistory();
        }
    }

    public void RefreshHistory()
    {
        History.Clear();
        foreach (var entry in App.UserState.History)
        {
            History.Add(entry);
        }
    }

    private void RefreshLocalizedTexts()
    {
        InitCategories();
        RefreshCommands();
        RefreshHistory();
    }
}