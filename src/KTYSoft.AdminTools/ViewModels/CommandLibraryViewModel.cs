using System.Collections;
using System.Collections.ObjectModel;
using KTYSoft.AdminTools.Core.CommandExecution;
using KTYSoft.AdminTools.Core.Models;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class CategoryItem
{
    public required string Value { get; init; }
    public required string Title { get; init; }
}

/// <summary>Komut tanımının ekranda gösterilen, dile ve favori durumuna göre güncellenen hali.</summary>
public sealed class CommandItem(CommandDefinition definition, bool isFavorite) : ObservableObject
{
    public CommandDefinition Definition { get; } = definition;
    public string Command => Definition.Command;
    public CommandRisk Risk => Definition.Risk;
    public bool RequiresAdmin => Definition.RequiresAdmin;
    public bool RequiresHost => Definition.RequiresHost;

    public string Name => Localize(Definition.NameTr, Definition.Name);
    public string Description => Localize(Definition.DescriptionTr, Definition.Description);

    private bool _isFavorite = isFavorite;
    public bool IsFavorite
    {
        get => _isFavorite;
        set => SetProperty(ref _isFavorite, value);
    }

    private static string Localize(string? turkish, string english) =>
        LocalizationService.Instance.IsTurkish && !string.IsNullOrEmpty(turkish) ? turkish : english;
}

public sealed class CommandLibraryViewModel : ObservableObject
{
    private const string AllCategories = "*";
    private const string FavoritesCategory = "★";

    private readonly CommandRunner _runner = new();
    private readonly List<OutputEntry> _allOutput = new();
    private CancellationTokenSource? _cts;

    public CommandLibraryViewModel()
    {
        RunCommandCommand = new RelayCommand(async _ => await RunSelectedAsync(), () => !IsRunning);
        CancelRunCommand = new RelayCommand(_ => _cts?.Cancel(), () => IsRunning);
        ToggleFavoriteCommand = new RelayCommand(_ => ToggleFavorite(), () => SelectedCommand != null);
        CopyCommandTextCommand = new RelayCommand(_ => Copy(SelectedCommand!.Command), () => SelectedCommand != null);

        CopyOutputCommand = new RelayCommand(selected => CopyOutput(selected as IList), () => Output.Count > 0);
        ClearOutputCommand = new RelayCommand(_ => ClearOutput(), () => _allOutput.Count > 0);
        SaveOutputCommand = new RelayCommand(_ => SaveOutput(), () => Output.Count > 0);
        ClearHistoryCommand = new RelayCommand(_ => ClearHistory(), () => History.Count > 0);

        LocalizationService.Instance.PropertyChanged += (_, _) => InitCategories();
        InitCategories();
        RefreshHistory();
    }

    public ObservableCollection<CategoryItem> Categories { get; } = new();
    public ObservableCollection<CommandItem> Commands { get; } = new();
    public ObservableCollection<OutputEntry> Output { get; } = new();
    public ObservableCollection<HistoryEntry> History { get; } = new();

    public RelayCommand RunCommandCommand { get; }
    public RelayCommand CancelRunCommand { get; }
    public RelayCommand ToggleFavoriteCommand { get; }
    public RelayCommand CopyCommandTextCommand { get; }
    public RelayCommand CopyOutputCommand { get; }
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
                RefreshCommands();
            }
        }
    }

    private CommandItem? _selectedCommand;
    public CommandItem? SelectedCommand
    {
        get => _selectedCommand;
        set
        {
            if (SetProperty(ref _selectedCommand, value))
            {
                StatusText = string.Empty;
                ToggleFavoriteCommand.RaiseCanExecuteChanged();
                CopyCommandTextCommand.RaiseCanExecuteChanged();
            }
        }
    }

    private string _host = "google.com";
    /// <summary>Sunucu adı isteyen komutlarda (ping, tracert...) kullanılır.</summary>
    public string Host
    {
        get => _host;
        set => SetProperty(ref _host, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    public bool HasNoResults => Commands.Count == 0;

    /// <summary>Genel aramadan gelen komutu, onu gizleyebilecek süzgeçleri kaldırarak seçer.</summary>
    public void ShowCommand(string id)
    {
        SearchText = string.Empty;
        SelectedCategoryItem = Categories.First();
        SelectedCommand = Commands.FirstOrDefault(c => c.Definition.Id == id);
    }

    private void InitCategories()
    {
        var loc = LocalizationService.Instance;
        var selected = SelectedCategoryItem?.Value ?? AllCategories;

        Categories.Clear();
        Categories.Add(new CategoryItem { Value = AllCategories, Title = loc["Lib.All"] });
        Categories.Add(new CategoryItem { Value = FavoritesCategory, Title = loc["Lib.Favorites"] });
        foreach (var category in App.Commands.Categories)
        {
            Categories.Add(new CategoryItem { Value = category, Title = CategoryLocalizer.Localize(category) });
        }

        SelectedCategoryItem = Categories.FirstOrDefault(c => c.Value == selected) ?? Categories[0];
    }

    private void RefreshCommands()
    {
        var category = SelectedCategoryItem?.Value ?? AllCategories;
        var selectedId = SelectedCommand?.Definition.Id;

        Commands.Clear();
        foreach (var definition in App.Commands.Search(SearchText))
        {
            var isFavorite = App.UserState.IsFavorite(definition.Id);
            if (category == AllCategories
                || (category == FavoritesCategory && isFavorite)
                || string.Equals(category, definition.Category, StringComparison.OrdinalIgnoreCase))
            {
                Commands.Add(new CommandItem(definition, isFavorite));
            }
        }

        SelectedCommand = Commands.FirstOrDefault(c => c.Definition.Id == selectedId);
        OnPropertyChanged(nameof(HasNoResults));
    }

    private async Task RunSelectedAsync()
    {
        var loc = LocalizationService.Instance;
        if (IsRunning)
        {
            return;
        }

        if (SelectedCommand is not { } item)
        {
            StatusText = loc["Lib.NoSelection"];
            return;
        }

        var definition = item.Definition;
        string command;
        try
        {
            command = definition.BuildCommand(Host);
        }
        catch (ArgumentException)
        {
            StatusText = loc["Err.InvalidHost"];
            return;
        }

        // Yönetici gerektiren komut: uygulama yükseltilmemişse yeniden başlatma seçeneği sun (TASK-014).
        if (!DialogService.EnsureElevated(definition.RequiresAdmin, item.Name))
        {
            return;
        }

        if (definition.Risk != CommandRisk.Safe
            && !DialogService.Confirm(
                $"{loc["Lib.ConfirmRun"]}{Environment.NewLine}{Environment.NewLine}{item.Description}{Environment.NewLine}{command}",
                item.Name, definition.Risk))
        {
            return;
        }

        using var cts = new CancellationTokenSource();
        _cts = cts;
        IsRunning = true;
        StatusText = string.Empty;
        AppendOutput($"> {command}", OutputKind.Information);

        try
        {
            // Progress<T> satırları UI thread'inde, geldikçe ekler.
            var progress = new Progress<OutputLine>(line =>
            {
                if (!string.IsNullOrWhiteSpace(line.Text))
                {
                    AppendOutput(line.Text, line.IsError ? OutputKind.Error : OutputKind.Information);
                }
            });
            TimeSpan? timeout = definition.TimeoutSeconds is { } seconds ? TimeSpan.FromSeconds(seconds) : null;
            var result = await _runner.RunAsync(
                command, definition.Shell, definition.RequiresAdmin, cts.Token, timeout, progress);

            AppendSummary(result);
            App.UserState.AddHistory(new HistoryEntry
            {
                Date = DateTime.Now,
                Command = command,
                CommandId = definition.Id,
                Category = definition.Category,
                ExitCode = result.ExitCode,
                Duration = result.Duration
            });
            RefreshHistory();

            if (result.ExitCode != 0)
            {
                App.Logger?.Warning($"Komut çıkış kodu {result.ExitCode} ile bitti: {command}");
            }
        }
        catch (Exception ex)
        {
            AppendOutput(ex.Message, OutputKind.Error);
            App.Logger?.Error("Komut çalıştırma hatası.", ex);
        }
        finally
        {
            _cts = null;
            IsRunning = false;
        }
    }

    private void AppendSummary(CommandResult result)
    {
        var loc = LocalizationService.Instance;
        if (result.Cancelled)
        {
            AppendOutput(loc["Err.OperationCancelled"], OutputKind.Warning);
        }
        else if (result.TimedOut)
        {
            AppendOutput(loc["Err.Timeout"], OutputKind.Error);
        }
        else if (!string.IsNullOrEmpty(result.ErrorMessage))
        {
            AppendOutput(result.ErrorMessage, OutputKind.Error);
        }

        AppendOutput(
            $"{loc["Common.ExitCode"]}: {result.ExitCode}  |  {loc["Common.Duration"]}: {result.Duration.TotalSeconds:0.00} {loc["Common.SecondsShort"]}",
            result.ExitCode == 0 ? OutputKind.Success : OutputKind.Error);
    }

    internal void AppendOutput(string text, OutputKind kind)
    {
        var entry = new OutputEntry(text, kind);
        _allOutput.Add(entry);
        if (PassesFilter(entry))
        {
            Output.Add(entry);
        }

        RaiseOutputCommands();
    }

    private bool PassesFilter(OutputEntry entry) =>
        string.IsNullOrWhiteSpace(OutputSearchText)
        || entry.Text.Contains(OutputSearchText.Trim(), StringComparison.CurrentCultureIgnoreCase);

    private void ApplyOutputFilter()
    {
        Output.Clear();
        foreach (var entry in _allOutput.Where(PassesFilter))
        {
            Output.Add(entry);
        }

        RaiseOutputCommands();
    }

    private void RaiseOutputCommands()
    {
        CopyOutputCommand.RaiseCanExecuteChanged();
        ClearOutputCommand.RaiseCanExecuteChanged();
        SaveOutputCommand.RaiseCanExecuteChanged();
    }

    /// <summary>Seçili satırları, seçim yoksa görünen tüm satırları kopyalar.</summary>
    private void CopyOutput(IList? selected)
    {
        var chosen = selected?.OfType<OutputEntry>().ToHashSet();
        var lines = chosen is { Count: > 0 } ? Output.Where(chosen.Contains) : Output;
        Copy(string.Join(Environment.NewLine, lines.Select(o => o.Text)));
    }

    private void Copy(string text)
    {
        var loc = LocalizationService.Instance;
        StatusText = DialogService.CopyToClipboard(text) ? loc["Out.Copied"] : loc["Out.CopyFailed"];
    }

    private void ClearOutput()
    {
        _allOutput.Clear();
        ApplyOutputFilter();
    }

    private void SaveOutput()
    {
        var loc = LocalizationService.Instance;
        var path = DialogService.SaveTextFile(
            $"admintoolbox-output-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            string.Join(Environment.NewLine, Output.Select(o => o.Text)),
            loc["Out.SaveDialogTitle"]);
        if (path != null)
        {
            StatusText = loc["Out.Saved"];
        }
    }

    private void ToggleFavorite()
    {
        if (SelectedCommand is not { } item)
        {
            return;
        }

        item.IsFavorite = App.UserState.ToggleFavorite(item.Definition.Id);
        if (SelectedCategoryItem?.Value == FavoritesCategory)
        {
            RefreshCommands();
        }
    }

    private void ClearHistory()
    {
        var loc = LocalizationService.Instance;
        if (DialogService.Confirm(loc["Lib.ConfirmClearHistory"], loc["Lib.ClearHistory"]))
        {
            App.UserState.ClearHistory();
            RefreshHistory();
        }
    }

    private void RefreshHistory()
    {
        History.Clear();
        foreach (var entry in App.UserState.History)
        {
            History.Add(entry);
        }

        ClearHistoryCommand.RaiseCanExecuteChanged();
    }
}
