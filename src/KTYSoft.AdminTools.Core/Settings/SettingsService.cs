using KTYSoft.AdminTools.Core.Data;

namespace KTYSoft.AdminTools.Core.Settings;

/// <summary>
/// Kullanıcı ayarları.
/// </summary>
public sealed class AppSettings
{
    public string Language { get; set; } = "tr";
    public string Theme { get; set; } = "Light";
    public int MaxHistory { get; set; } = 300;
}

/// <summary>
/// Ayarların yüklenmesi ve kaydedilmesi.
/// </summary>
public sealed class SettingsService
{
    private readonly string _filePath;
    private readonly object _lock = new();

    public SettingsService(string dataDirectory)
    {
        _filePath = Path.Combine(dataDirectory, "settings.json");
    }

    public AppSettings Load()
    {
        lock (_lock)
        {
            return JsonStore.Load<AppSettings>(_filePath) ?? new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        lock (_lock)
        {
            try
            {
                JsonStore.Save(_filePath, settings);
            }
            catch
            {
                // Kayıt hatası uygulamayı durdurmamalıdır.
            }
        }
    }
}