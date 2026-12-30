using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class EnvVarItem : ObservableObject
{
    private const string Mask = "••••••••";

    private static readonly string[] SecretMarkers =
        { "TOKEN", "SECRET", "PASSWORD", "PASSWD", "PWD", "APIKEY", "API_KEY", "ACCESS_KEY", "PRIVATE_KEY", "CREDENTIAL" };

    public EnvVarItem(string name, string value)
    {
        Name = name;
        Value = value;
        IsSecret = SecretMarkers.Any(m => name.Contains(m, StringComparison.OrdinalIgnoreCase));
        ToggleCommand = new RelayCommand(_ =>
        {
            _isRevealed = !_isRevealed;
            OnPropertyChanged(nameof(DisplayValue));
        });
    }

    public string Name { get; }
    public string Value { get; }

    /// <summary>Adı token/parola gibi görünen değerler ekranda maskeli açılır.</summary>
    public bool IsSecret { get; }

    private bool _isRevealed;
    public string DisplayValue => IsSecret && !_isRevealed ? Mask : Value;

    public RelayCommand ToggleCommand { get; }
}

/// <summary>
/// Ortam değişkenleri (TASK-019). Yalnızca görüntüleme + kopyalama + panel açma.
/// Doğrudan PATH düzenleme yapılmaz.
/// </summary>
public sealed class EnvironmentVariablesViewModel : ObservableObject
{
    public EnvironmentVariablesViewModel()
    {
        CopyCommand = new RelayCommand(item => Copy(item as EnvVarItem));
        CopyPathCommand = new RelayCommand(_ => CopyText(PathValue));
        OpenEnvCommand = new RelayCommand(_ => OpenEnvironmentPanel());
        RefreshCommand = new RelayCommand(_ => RefreshData());
        RefreshData();
    }

    public RelayCommand CopyCommand { get; }
    public RelayCommand CopyPathCommand { get; }
    public RelayCommand OpenEnvCommand { get; }
    public RelayCommand RefreshCommand { get; }

    public ObservableCollection<EnvVarItem> UserVariables { get; } = new();
    public ObservableCollection<EnvVarItem> SystemVariables { get; } = new();

    private string _pathValue = string.Empty;
    /// <summary>Etkin PATH: sistem girdileri, ardından kullanıcı girdileri; her satırda bir klasör.</summary>
    public string PathValue
    {
        get => _pathValue;
        private set => SetProperty(ref _pathValue, value);
    }

    private string _statusText = string.Empty;
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private void RefreshData()
    {
        StatusText = string.Empty;
        try
        {
            Load(SystemVariables, EnvironmentVariableTarget.Machine);
            Load(UserVariables, EnvironmentVariableTarget.User);
            PathValue = string.Join(Environment.NewLine, SystemVariables.Concat(UserVariables)
                .Where(v => v.Name.Equals("Path", StringComparison.OrdinalIgnoreCase))
                .SelectMany(v => v.Value.Split(';', StringSplitOptions.RemoveEmptyEntries)));
        }
        catch (Exception ex)
        {
            StatusText = ex.Message;
            App.Logger?.Error("Ortam değişkenleri okunamadı.", ex);
        }
    }

    private static void Load(ObservableCollection<EnvVarItem> target, EnvironmentVariableTarget scope)
    {
        target.Clear();
        foreach (var item in Environment.GetEnvironmentVariables(scope)
                     .Cast<DictionaryEntry>()
                     .Select(e => new EnvVarItem((string)e.Key, e.Value as string ?? string.Empty))
                     .OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase))
        {
            target.Add(item);
        }
    }

    private void Copy(EnvVarItem? item)
    {
        if (item != null)
        {
            CopyText($"{item.Name}={item.Value}");
        }
    }

    private void CopyText(string text)
    {
        var loc = LocalizationService.Instance;
        StatusText = DialogService.CopyToClipboard(text) ? loc["Out.Copied"] : loc["Out.CopyFailed"];
    }

    private static void OpenEnvironmentPanel()
    {
        try
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "rundll32.exe",
                Arguments = "sysdm.cpl,EditEnvironmentVariables",
                UseShellExecute = true
            })?.Dispose();
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Ortam değişkenleri paneli açılamadı — {ex.Message}");
        }
    }
}
