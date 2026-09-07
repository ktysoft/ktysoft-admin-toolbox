using System.ComponentModel;
using System.Globalization;
using System.Resources;

namespace KTYSoft.AdminTools.Infrastructure;

/// <summary>
/// Türkçe (varsayılan) ve İngilizce dil desteği sağlar.
/// Dil değiştiğinde UI binding'ler otomatik güncellenir.
/// </summary>
public sealed class LocalizationService : INotifyPropertyChanged
{
    public static LocalizationService Instance { get; } = new();

    private const string BaseName = "KTYSoft.AdminTools.Resources.Resources";
    private ResourceManager? _manager;
    private CultureInfo _culture = CultureInfo.GetCultureInfo("tr-TR");

    private LocalizationService()
    {
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CultureInfo Culture
    {
        get => _culture;
        set
        {
            _culture = value;
            CultureInfo.CurrentUICulture = value;
            CultureInfo.DefaultThreadCurrentUICulture = value;
            _manager = null;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs("Item"));
        }
    }

    public string Language
    {
        get => _culture.TwoLetterISOLanguageName;
        set => Culture = value switch
        {
            "en" => CultureInfo.GetCultureInfo("en-US"),
            _ => CultureInfo.GetCultureInfo("tr-TR")
        };
    }

    public bool IsTurkish => _culture.TwoLetterISOLanguageName == "tr";

    public string this[string key]
    {
        get
        {
            try
            {
                _manager ??= new ResourceManager(BaseName, typeof(LocalizationService).Assembly);
                var value = _manager.GetString(key, _culture);
                return string.IsNullOrEmpty(value) ? key : value;
            }
            catch
            {
                return key;
            }
        }
    }

    public string Get(string key) => this[key];
}