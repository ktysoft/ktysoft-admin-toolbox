using System.Windows;
using System.Windows.Markup;

namespace KTYSoft.AdminTools.Infrastructure;

/// <summary>
/// Yerelleştirilmiş metinleri XAML içinde bağlar: {l10n:Loc Nav.Dashboard}
/// Dil değişiminde otomatik güncellenir.
/// </summary>
public sealed class LocExtension : MarkupExtension
{
    public string Key { get; set; }

    public LocExtension(string key)
    {
        Key = key;
    }

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        var svc = LocalizationService.Instance;
        var binding = new System.Windows.Data.Binding
        {
            Path = new PropertyPath($"Item[{Key}]"),
            Source = svc,
            Mode = System.Windows.Data.BindingMode.OneWay
        };
        return binding.ProvideValue(serviceProvider);
    }
}