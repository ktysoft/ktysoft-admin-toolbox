using System.Windows;
using KTYSoft.AdminTools.Core.Settings;
using KTYSoft.AdminTools.Infrastructure;

namespace KTYSoft.AdminTools.ViewModels;

public sealed class SettingsViewModel : ObservableObject
{
    public SettingsViewModel()
    {
        SelectLanguageCommand = new RelayCommand(_ => SetLanguage("tr"));
        SelectEnglishCommand = new RelayCommand(_ => SetLanguage("en"));
        SelectLightThemeCommand = new RelayCommand(_ => SetTheme("Light"));
        SelectDarkThemeCommand = new RelayCommand(_ => SetTheme("Dark"));
    }

    public RelayCommand SelectLanguageCommand { get; }
    public RelayCommand SelectEnglishCommand { get; }
    public RelayCommand SelectLightThemeCommand { get; }
    public RelayCommand SelectDarkThemeCommand { get; }

    private string _language = LocalizationService.Instance.Language;
    public string Language
    {
        get => _language;
        private set => SetProperty(ref _language, value);
    }

    private string _theme = App.SettingsService?.Load()?.Theme ?? "Light";
    public string Theme
    {
        get => _theme;
        private set => SetProperty(ref _theme, value);
    }

    public bool IsAdmin => Core.SystemInformation.SystemInfoService.IsAdministrator();

    private void SetLanguage(string lang)
    {
        LocalizationService.Instance.Language = lang;
        Language = lang;
        SaveSettings();
    }

    private void SetTheme(string theme)
    {
        var themeService = new ThemeService();
        themeService.Apply(
            theme == "Dark" ? ThemeService.AppTheme.Dark : ThemeService.AppTheme.Light,
            Application.Current.Resources);
        Theme = theme;
        SaveSettings();
    }

    private void SaveSettings()
    {
        var settings = new AppSettings
        {
            Language = Language,
            Theme = Theme
        };
        App.SettingsService?.Save(settings);
    }
}
