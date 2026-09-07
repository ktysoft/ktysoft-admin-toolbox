using KTYSoft.AdminTools.Infrastructure;
using KTYSoft.AdminTools.ViewModels;

namespace KTYSoft.AdminTools.ViewModels;

/// <summary>
/// Kenar çubuğundaki bir navigasyon öğesini temsil eder.
/// </summary>
public sealed class NavItem : ObservableObject
{
    public required string Glyph { get; init; }
    public required string TitleKey { get; init; }
    public required string Target { get; init; }
    public string Title => LocalizationService.Instance[TitleKey];

    private bool _isSelected;
    public bool IsSelected
    {
        get => _isSelected;
        set => SetProperty(ref _isSelected, value);
    }

    public void NotifyTitleChanged() => OnPropertyChanged(nameof(Title));
}