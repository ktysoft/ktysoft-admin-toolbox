using System.Text.RegularExpressions;

namespace KTYSoft.AdminTools.Tests;

/// <summary>
/// Servis Yöneticisi çökmesinin gerileme testi: XAML'de {StaticResource X}
/// ile kullanılan her anahtar, uygulama kaynaklarında tanımlı olmalıdır.
/// Tanımsız anahtar -> XamlParseException -> sayfa çökmesi.
/// (DataTemplate içindeki anahtarlar satırlar veri alınca çözümlenir,
///  bu yüzden smoke testi bu sınıf hatayı yakalayamaz.)
/// </summary>
public sealed partial class XamlResourceAuditTests
{
    [Fact]
    public void AllStaticResources_ResolveToDefinedKeys()
    {
        var uiRoot = FindUiRoot();
        var definitionFiles = new[]
        {
            Path.Combine(uiRoot, "App.xaml"),
            Path.Combine(uiRoot, "Resources", "Controls.xaml"),
            Path.Combine(uiRoot, "Resources", "Themes", "Light.xaml"),
            Path.Combine(uiRoot, "Resources", "Themes", "Dark.xaml"),
        };

        var defined = new HashSet<string>(StringComparer.Ordinal);
        foreach (var file in definitionFiles)
        {
            Assert.True(File.Exists(file), $"Kaynak dosyası bulunamadı: {file}");
            foreach (Match m in KeyRegex().Matches(File.ReadAllText(file)))
            {
                defined.Add(m.Groups[1].Value);
            }
        }

        var usageFiles = Directory.GetFiles(uiRoot, "*.xaml", SearchOption.AllDirectories);
        var missing = new List<string>();
        foreach (var file in usageFiles)
        {
            foreach (Match m in StaticResourceRegex().Matches(File.ReadAllText(file)))
            {
                var key = m.Groups[1].Value;
                if (!defined.Contains(key))
                {
                    missing.Add($"{Path.GetRelativePath(uiRoot, file)}: {key}");
                }
            }
        }

        Assert.True(missing.Count == 0,
            "Tanımsız StaticResource anahtarları (XamlParseException verir):\n" + string.Join('\n', missing));
    }

    private static string FindUiRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var candidate = Path.Combine(dir.FullName, "src", "KTYSoft.AdminTools", "App.xaml");
            if (File.Exists(candidate))
            {
                return Path.Combine(dir.FullName, "src", "KTYSoft.AdminTools");
            }

            dir = dir.Parent;
        }

        throw new DirectoryNotFoundException("Proje kökü bulunamadı.");
    }

    [GeneratedRegex("x:Key=\"([^\"]+)\"", RegexOptions.Compiled)]
    private static partial Regex KeyRegex();

    [GeneratedRegex(@"\{StaticResource ([A-Za-z0-9_.]+)\}", RegexOptions.Compiled)]
    private static partial Regex StaticResourceRegex();
}
