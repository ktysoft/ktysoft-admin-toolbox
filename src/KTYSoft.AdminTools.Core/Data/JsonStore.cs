using System.Text.Json;
using System.Text.Json.Serialization;

namespace KTYSoft.AdminTools.Core.Data;

public static class JsonDefaults
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNameCaseInsensitive = true,
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };
}

/// <summary>
/// Küçük JSON dosyaları için okuma/yazma yardımcısı.
/// </summary>
public static class JsonStore
{
    /// <summary>Dosya yoksa ya da bozuksa default döner; uygulama çökmez.</summary>
    public static T? Load<T>(string filePath)
    {
        try
        {
            return File.Exists(filePath)
                ? JsonSerializer.Deserialize<T>(File.ReadAllText(filePath), JsonDefaults.Options)
                : default;
        }
        catch
        {
            return default;
        }
    }

    /// <summary>Önce geçici dosyaya yazar; yarım kalan yazma mevcut dosyayı bozmaz.</summary>
    public static void Save<T>(string filePath, T value)
    {
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempPath = filePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(value, JsonDefaults.Options));
        File.Move(tempPath, filePath, overwrite: true);
    }
}
