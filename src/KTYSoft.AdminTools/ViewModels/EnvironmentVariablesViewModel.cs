using System.Collections.ObjectModel;
using System.Diagnostics;
using Microsoft.Win32;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class EnvVarItem
{
    public EnvVarItem(string name, string value)
    {
        Name = name;
        Value = value;
    }

    public string Name { get; }
    public string Value { get; }
}

/// <summary>
/// Ortam değişkenleri (TASK-019). İlk sürümde yalnızca görüntüleme + kopyalama + panel açma.
/// Doğrudan PATH düzenleme yapılmaz.
/// </summary>
public sealed class EnvironmentVariablesViewModel : ObservableObject
{
    public EnvironmentVariablesViewModel()
    {
        CopyCommand = new RelayCommand(item => Copy((EnvVarItem)item!));
        OpenEnvCommand = new RelayCommand(_ => OpenEnvironmentPanel());
        RefreshData();
    }

    public RelayCommand CopyCommand { get; }
    public RelayCommand OpenEnvCommand { get; }

    public ObservableCollection<EnvVarItem> UserVariables { get; } = new();
    public ObservableCollection<EnvVarItem> SystemVariables { get; } = new();
    public string? PathValue { get; private set; }

    public bool HasPath => !string.IsNullOrEmpty(PathValue);

    public void RefreshData()
    {
        UserVariables.Clear();
        SystemVariables.Clear();

        try
        {
            foreach (var name in Environment.GetEnvironmentVariables(EnvironmentVariableTarget.User).Keys)
            {
                var value = Environment.GetEnvironmentVariable(name.ToString()!, EnvironmentVariableTarget.User);
                UserVariables.Add(new EnvVarItem(name.ToString()!, value ?? string.Empty));
            }
        }
        catch { }

        try
        {
            foreach (var name in Environment.GetEnvironmentVariables(EnvironmentVariableTarget.Machine).Keys)
            {
                var value = Environment.GetEnvironmentVariable(name.ToString()!, EnvironmentVariableTarget.Machine);
                SystemVariables.Add(new EnvVarItem(name.ToString()!, value ?? string.Empty));
            }
        }
        catch { }

        try
        {
            var path = System.Environment.GetEnvironmentVariable("Path", EnvironmentVariableTarget.Machine);
            PathValue = path;
        }
        catch
        {
            PathValue = null;
        }

        OnPropertyChanged(nameof(HasPath));
        OnPropertyChanged(nameof(PathValue));
    }

    private static void Copy(EnvVarItem item)
    {
        if (item != null)
        {
            System.Windows.Clipboard.SetText($"{item.Name}={item.Value}");
        }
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
            });
        }
        catch (Exception ex)
        {
            App.Logger?.Warning($"Ortam değişkenleri paneli açılamadı — {ex.Message}");
        }
    }
}