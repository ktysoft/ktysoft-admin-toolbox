using System.Windows;

namespace KTYSoft.AdminTools.Infrastructure;

/// <summary>
/// Aydınlık / karanlık tema arasında geçiş yapar.
/// </summary>
public sealed class ThemeService
{
    public enum AppTheme
    {
        Light,
        Dark
    }

    private const string LightSource = "Resources/Themes/Light.xaml";
    private const string DarkSource = "Resources/Themes/Dark.xaml";
    private AppTheme _current = AppTheme.Light;

    public AppTheme Current => _current;

    public bool IsDark => _current == AppTheme.Dark;

    public void Apply(AppTheme theme, ResourceDictionary appResources)
    {
        _current = theme;
        var loader = new Uri(LightSource, UriKind.Relative);

        if (theme == AppTheme.Dark)
        {
            loader = new Uri(DarkSource, UriKind.Relative);
        }

        var old = appResources.MergedDictionaries.FirstOrDefault(d =>
            d.Source != null &&
            (d.Source.OriginalString == LightSource || d.Source.OriginalString == DarkSource));

        if (old != null)
        {
            appResources.MergedDictionaries.Remove(old);
        }

        appResources.MergedDictionaries.Insert(0, new ResourceDictionary { Source = loader });
    }
}